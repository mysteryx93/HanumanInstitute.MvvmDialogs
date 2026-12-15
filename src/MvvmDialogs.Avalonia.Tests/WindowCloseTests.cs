namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

/// <summary>
/// Observes the outcomes of close requests against actual Avalonia ownership.
/// </summary>
[Trait("Category", "Integration")]
public class WindowCloseTests : IAsyncDisposable
{
    private readonly HeadlessSession _ui = new();
    public ValueTask DisposeAsync() => _ui.DisposeAsync();

    [Fact(Explicit = true)]
    public Task ShowAsync_CustomViewFailedThenRetried_TracksOnlyTheOpenView() => _ui.Run(async () =>
    {
        var locator = new StrongViewLocator();
        var view = new FakeView { ShowException = new InvalidOperationException() };
        locator.RegisterCustom<FakeDialogModel, FakeView>(() => view);
        var manager = new DialogManager(locator);
        var service = new DialogService(manager);
        var model = new FakeDialogModel();

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ShowAsync(null, model, null, TestContext.Current.CancellationToken));
        Assert.Null(manager.FindViewByViewModel(model));
        view.ShowException = null;
        await service.ShowAsync(null, model, null, TestContext.Current.CancellationToken);

        Assert.Same(view, manager.FindViewByViewModel(model));
        Assert.True(service.Close(model));
        Assert.Equal(1, view.CloseCount);
        Assert.Null(manager.FindViewByViewModel(model));
    });

    [Fact(Explicit = true)]
    public Task Show_FromWorkerThread_LoadsWindowBeforeReturning() => _ui.Run(async () =>
    {
        var locator = new StrongViewLocator();
        locator.RegisterWindow<FirstViewModel, Window>();
        var service = new DialogService(new DialogManager(locator));
        var model = new FirstViewModel();
        try
        {
            var loadsOnReturn = await Task.Run(() =>
            {
                service.Show(null, model);
                return model.LoadedCount;
            }, TestContext.Current.CancellationToken);

            Assert.Equal(1, loadsOnReturn);
        }
        finally
        {
            model.OnRequestClose();
        }
    });

    [Fact(Explicit = true)]
    public Task ShowAsync_DesktopWindowReturnsWhileTheWindowIsOpen() => _ui.Run(async () =>
    {
        var locator = new StrongViewLocator();
        locator.RegisterWindow<FirstViewModel, Window>();
        var service = new DialogService(new DialogManager(locator));
        var model = new FirstViewModel();
        try
        {
            await service.ShowAsync(null, model, NavigationAction.Push, TestContext.Current.CancellationToken);
            Assert.Equal(1, model.LoadedCount);
            Assert.Equal(0, model.ClosedCount);
        }
        finally
        {
            model.OnRequestClose();
        }
        Assert.Equal(1, model.ClosedCount);
    });

    [Fact(Explicit = true)]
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
    [Theory(Explicit = true)]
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
        locator.Register<NavigationManager, Window>(() => window);
        var manager = new DialogManager(locator);
        var service = new DialogService(manager);
        service.Show(null, model);
        _ui.ShowWindow(window);

        try
        {
            window.Close();
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            Assert.Equal(approve ? ["ask 1", "close 1"] : new[] { "ask 1" }, log);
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

    [Theory(Explicit = true)]
    [InlineData(true)]
    [InlineData(false)]
    public Task Close_DescendantDeclines_StopsUntilRetry(bool native) => _ui.Run(async () =>
    {
        using var host = new WindowHost();
        var log = new List<string>();
        var app = host.Open(new ReactiveObject());
        var child = host.Open(new ReactiveObject(), app);
        var document = new Document(1, log);
        var editor = host.Open(document, child);
        var outside = host.Open(new ReactiveObject());
        child.Closed += (_, _) => log.Add("close child");
        app.Closed += (_, _) => log.Add("close app");

        await RequestCloseAsync();

        Assert.Equal(["ask 1"], log);
        Assert.True(app.IsVisible && child.IsVisible && editor.IsVisible);

        document.Approve = true;
        await RequestCloseAsync();

        Assert.Equal(["ask 1", "ask 1", "close 1", "close child", "close app"], log);
        Assert.True(outside.IsVisible);

        async Task RequestCloseAsync()
        {
            if (native)
            {
                app.Ref.Close();
            }
            else
            {
                host.Service.Close(app.ViewModel);
            }
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
        }
    });

    [Fact(Explicit = true)]
    public Task Close_ChildNativeHandlerVetoesItsDirectClose_LeavesOwnerOpen() => _ui.Run(async () =>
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
        child.Ref.Closing += (_, e) => e.Cancel |= e.CloseReason == WindowCloseReason.WindowClosing;

        app.Ref.Close();
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);

        Assert.Equal(["ask 1"], log);
        Assert.True(app.IsVisible && child.IsVisible);
    });

    [Fact(Explicit = true)]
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

    [Fact(Explicit = true)]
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

    [Fact(Explicit = true)]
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

    [Theory(Explicit = true)]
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

    private class Document(int id, List<string> log) : ReactiveObject, IViewClosing, IViewClosed
    {
        public bool Approve { get; set; }
        public Task<bool> Answer { get; init; }

        public void OnClosing(CancelEventArgs e) => e.Cancel = true;

        public async Task OnClosingAsync(CancelEventArgs e)
        {
            log.Add($"ask {id}");
            e.Cancel = !(Answer == null ? Approve : await Answer);
        }

        public void OnClosed() => log.Add($"close {id}");
    }

    // Headless has no classic desktop lifetime, so supply the open-window lookup.
    private class WindowHost : DialogManager, IDisposable
    {
        private readonly List<ViewWrapper> _windows = [];

        public IDialogService Service => field ??= new DialogService(this);

        public ViewWrapper Open(INotifyPropertyChanged model, ViewWrapper owner = null)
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
