namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

/// <summary>
/// Observes the outcomes of close requests against actual Avalonia ownership.
/// </summary>
public class WindowCloseTests : IAsyncDisposable
{
    private readonly HeadlessSession _ui = new();
    public ValueTask DisposeAsync() => _ui.DisposeAsync();

    [Fact]
    public Task ShowAsync_DesktopWindowReturnsWhileTheWindowIsOpen() => _ui.Run(async () =>
    {
        var locator = new StrongViewLocator();
        locator.RegisterWindow<FirstViewModel, Window>();
        var service = new DialogService(new DialogManager(locator));
        var model = new FirstViewModel();
        try
        {
            await service.ShowAsync(null, model, new ShowOptions(), TestContext.Current.CancellationToken);
            Assert.Equal(1, model.LoadedCount);
            Assert.Equal(0, model.ClosedCount);
        }
        finally
        {
            model.OnRequestClose();
        }
        Assert.Equal(1, model.ClosedCount);
    });

    [Fact]
    public Task AsWrapper_OrdinaryDataContext_PreservesContext() => _ui.Run(() =>
    {
        var context = new object();
        var window = new Window
        {
            DataContext = context
        };

        var wrapper = window.AsWrapper();

        Assert.Same(window, wrapper.Ref);
        Assert.Same(context, window.DataContext);
        Assert.Null(wrapper.ViewModel);
    });

    /// <summary>
    /// Checks the navigation ViewModel's veto when the host window is closed.
    /// </summary>
    /// <param name="approve">Whether the ViewModel allows closure.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task Close_NavigationHost_RespectsPageDecision(bool approve) => _ui.Run(async () =>
    {
        var log = new List<string>();
        var model = new Document(1, log)
        {
            Approve = approve
        };
        var window = new Window();
        var locator = new StrongViewLocator
        {
            ForceSinglePageNavigation = true
        };
        locator.Register<Document, UserControl>();
        var manager = new DialogManager(locator, customNavigationRoot: window);
        var service = new DialogService(manager);
        service.Show(null, model);
        _ui.ShowWindow(window);

        try
        {
            window.Close();
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            Assert.Equal(
                approve
                    ? ["ask 1", "close 1"]
                    : new[]
                    {
                        "ask 1"
                    },
                log);
            Assert.Equal(!approve, window.IsVisible);
        }
        finally
        {
            if (window.IsVisible)
            {
                model.Approve = true;
                window.Close();
                await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            }
        }
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task Close_ThirdGrandchildDeclines_StopsUntilRetry(bool native) => _ui.Run(async () =>
    {
        using var host = new WindowHost();
        var app = host.Open(new ReactiveObject());
        var child = host.Open(new ReactiveObject(), app);
        var log = new List<string>();
        var documents = Enumerable.Range(1, 5).Select(i => new Document(i, log)
        {
            Approve = i != 3
        }).ToArray();
        var windows = documents.Select(x => host.Open(x, child)).ToArray();
        var outside = host.Open(new ReactiveObject());
        child.Closed += (_, _) => log.Add("close child");
        app.Closed += (_, _) => log.Add("close app");

        RequestClose();
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);

        Assert.Equal(["ask 1", "close 1", "ask 2", "close 2", "ask 3"], log);
        Assert.All(windows.Take(2), x => Assert.False(x.IsVisible));
        Assert.All(windows.Skip(2), x => Assert.True(x.IsVisible));
        Assert.True(app.IsVisible && child.IsVisible && outside.IsVisible);

        log.Clear();
        documents[2].Approve = true;
        RequestClose();
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);

        Assert.Equal(["ask 3", "close 3", "ask 4", "close 4", "ask 5", "close 5", "close child", "close app"], log);
        Assert.True(outside.IsVisible);

        void RequestClose()
        {
            if (native)
            {
                app.Ref.Close();
            }
            else
            {
                host.Service.Close(app.ViewModel);
            }
        }
    });

    [Fact]
    public Task Close_IntermediateOwnerDeclines_LeavesApprovedGrandchildClosed() => _ui.Run(async () =>
    {
        using var host = new WindowHost();
        var log = new List<string>();
        var app = host.Open(new ReactiveObject());
        var parent = host.Open(new Document(1, log), app);
        var leaf = host.Open(
            new Document(2, log)
            {
                Approve = true
            },
            parent);

        host.Service.Close(app.ViewModel);
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);

        Assert.Equal(["ask 2", "close 2", "ask 1"], log);
        Assert.False(leaf.IsVisible);
        Assert.True(parent.IsVisible && app.IsVisible);
    });

    [Fact]
    public Task Close_ChildNativeHandlerVetoesItsDirectClose_StopsBeforeNextChild() => _ui.Run(async () =>
    {
        using var host = new WindowHost();
        var log = new List<string>();
        var app = host.Open(new ReactiveObject());
        var child = host.Open(
            new Document(1, log)
            {
                Approve = true
            },
            app);
        host.Open(
            new Document(2, log)
            {
                Approve = true
            },
            app);
        child.Ref.Closing += (_, e) => e.Cancel |= e.CloseReason == WindowCloseReason.WindowClosing;

        app.Ref.Close();
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);

        Assert.Equal(["ask 1"], log);
        Assert.True(app.IsVisible && child.IsVisible);
    });

    [Fact]
    public Task Close_RequestedAgainWhileAnswerPending_AsksOnce() => _ui.Run(async () =>
    {
        using var host = new WindowHost();
        var log = new List<string>();
        var app = host.Open(new ReactiveObject());
        var answer = new TaskCompletionSource<bool>();
        var child = host.Open(
            new Document(1, log)
            {
                Answer = answer.Task
            },
            app);
        app.Ref.Close();
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);

        host.Service.Close(app.ViewModel);
        host.Service.Close(child.ViewModel);
        answer.SetResult(true);
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);

        Assert.Equal(["ask 1", "close 1"], log);
        Assert.False(app.IsVisible);
    });

    [Fact]
    public Task Close_NewChildDuringConfirmation_RequiresFreshRequest() => _ui.Run(async () =>
    {
        using var host = new WindowHost();
        var log = new List<string>();
        var app = host.Open(new ReactiveObject());
        var answer = new TaskCompletionSource<bool>();
        var child = host.Open(
            new Document(1, log)
            {
                Answer = answer.Task
            },
            app);
        app.Ref.Close();
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);

        var added = host.Open(new Document(2, log), child);
        answer.SetResult(true);
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);

        Assert.Equal(["ask 1"], log);
        Assert.True(app.IsVisible && child.IsVisible && added.IsVisible);
    });

    [Fact]
    public Task Close_LeafGainsChildDuringConfirmation_LeavesBothOpen() => _ui.Run(async () =>
    {
        using var host = new WindowHost();
        var log = new List<string>();
        var answer = new TaskCompletionSource<bool>();
        var owner = host.Open(
            new Document(1, log)
            {
                Answer = answer.Task
            });
        owner.Ref.Close();
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);

        var added = host.Open(new Document(2, log), owner);
        answer.SetResult(true);
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);

        Assert.Equal(["ask 1"], log);
        Assert.True(owner.IsVisible && added.IsVisible);
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task Close_ManagedSubtreeUnderExternalWindow_RespectsInitiator(bool closeManagedOwner) => _ui.Run(async () =>
    {
        using var host = new WindowHost();
        var external = new ViewWrapper();
        external.InitializeExisting(new ReactiveObject(), new Window());
        external.Show(null);
        try
        {
            var log = new List<string>();
            var owner = host.Open(new ReactiveObject(), external);
            var child = host.Open(
                new Document(1, log)
                {
                    Approve = true
                },
                owner);
            (closeManagedOwner ? owner : external).Close();
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            Assert.Equal(["ask 1", "close 1"], log);
            Assert.False(child.IsVisible);
            Assert.False(owner.IsVisible);
            Assert.True(external.IsVisible);
        }
        finally
        {
            external.Close();
        }
    });

    private sealed class Document(int id, List<string> log) : ReactiveObject, IViewClosing, IViewClosed
    {
        internal bool Approve { get; set; }
        internal Task<bool> Answer { get; init; }

        public void OnClosing(CancelEventArgs e) => e.Cancel = true;

        public async Task OnClosingAsync(CancelEventArgs e)
        {
            log.Add($"ask {id}");
            e.Cancel = !(Answer == null ? Approve : await Answer);
        }

        public void OnClosed() => log.Add($"close {id}");
    }

    // Headless has no classic desktop lifetime, so supply the open-window lookup.
    private sealed class WindowHost : DialogManager, IDisposable
    {
        private readonly List<ViewWrapper> _windows = [];

        internal IDialogService Service => field ??= new DialogService(this);

        internal ViewWrapper Open(INotifyPropertyChanged model, ViewWrapper owner = null)
        {
            var wrapper = new ViewWrapper();
            wrapper.InitializeExisting(
                model,
                new Window
                {
                    DataContext = model
                });
            RegisterView(model, wrapper);
            _windows.Add(wrapper);
            wrapper.Closed += (_, _) => _windows.Remove(wrapper);
            wrapper.Show(owner);
            return wrapper;
        }

        public override IView FindViewByViewModel(INotifyPropertyChanged viewModel) =>
            _windows.Find(x => ReferenceEquals(viewModel, x.ViewModel));

        public void Dispose()
        {
            foreach (var window in _windows.ToArray().Reverse())
            {
                window.ClosingConfirmed = true;
                window.Close();
            }
        }
    }
}
