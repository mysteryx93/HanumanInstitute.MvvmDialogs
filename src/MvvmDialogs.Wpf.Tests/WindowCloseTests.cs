namespace HanumanInstitute.MvvmDialogs.Wpf.Tests;

/// <summary>
/// Observes WPF window lifetimes through the library's close entry points.
/// </summary>
[Collection(nameof(WpfCollection))]
[Trait("Category", "Integration")]
public class WindowCloseTests(WpfSession session)
{
    [Theory(Explicit = true)]
    [InlineData(true)]
    [InlineData(false)]
    public Task Close_GrandchildDeclines_StopsUntilRetry(bool native) => session.RunAsync(async () =>
    {
        var service = CreateService();
        var log = new List<string>();
        var root = new FakeWindowOwner();
        var parent = new FakeWindowOwner();
        var veto = new FakeWindowDocument("veto", log);
        var leaf = new FakeWindowDocument("leaf", log) { Approve = true };
        service.Show(null, root);
        service.Show(root, parent);
        service.Show(parent, veto);
        service.Show(veto, leaf);
        var rootWindow = Assert.IsType<Window>(service.DialogManager.FindViewByViewModel(root)?.RefObj);

        RequestClose();
        await DrainDispatcherAsync();

        Assert.Equal(["ask leaf", "close leaf", "ask veto"], log);
        Assert.Null(service.DialogManager.FindViewByViewModel(leaf));
        Assert.NotNull(service.DialogManager.FindViewByViewModel(veto));
        Assert.NotNull(service.DialogManager.FindViewByViewModel(parent));
        Assert.True(rootWindow.IsVisible);

        log.Clear();
        veto.Approve = true;

        RequestClose();
        await DrainDispatcherAsync();

        Assert.Equal(["ask veto", "close veto"], log);
        Assert.Null(service.DialogManager.FindViewByViewModel(parent));
        Assert.False(rootWindow.IsVisible);

        void RequestClose()
        {
            if (native)
            {
                rootWindow.Close();
            }
            else
            {
                service.Close(root);
            }
        }
    });

    [Fact(Explicit = true)]
    public Task Close_ChildNativeHandlerVetoes_LeavesOwnerOpen() => session.RunAsync(async () =>
    {
        var service = CreateService();
        var log = new List<string>();
        var root = new FakeWindowOwner();
        var child = new FakeWindowDocument("child", log)
        {
            Approve = true
        };
        service.Show(null, root);
        service.Show(root, child);
        var childWindow = Assert.IsType<Window>(service.DialogManager.FindViewByViewModel(child)?.RefObj);
        childWindow.Closing += Veto;
        try
        {
            service.Close(root);
            await DrainDispatcherAsync();
            Assert.Equal(["ask child"], log);
            Assert.True(childWindow.IsVisible);
            Assert.NotNull(service.DialogManager.FindViewByViewModel(root));
        }
        finally
        {
            childWindow.Closing -= Veto;
            service.Close(root);
            await DrainDispatcherAsync();
        }

        static void Veto(object? sender, CancelEventArgs e) => e.Cancel = true;
    });

    [Fact(Explicit = true)]
    public Task ShowDialog_ModalOwnerCloses_ReturnsAfterApprovedChild() => session.RunAsync(() =>
    {
        var service = CreateService();
        var log = new List<string>();
        var root = new FakeWindowOwner();
        var modal = new FakeWindowDocument("modal", log)
        {
            Approve = true
        };
        var child = new FakeWindowDocument("child", log)
        {
            Approve = true
        };
        service.Show(null, root);
        var close = Dispatcher.CurrentDispatcher.InvokeAsync(
            () =>
            {
                service.Show(modal, child);
                service.Close(modal);
            },
            DispatcherPriority.Background);

        var result = service.ShowDialog(root, modal);

        Assert.True(result);
        Assert.True(close.Task.IsCompletedSuccessfully, close.Task.Exception?.ToString());
        Assert.Equal(["ask child", "close child", "ask modal", "close modal"], log);
        Assert.NotNull(service.DialogManager.FindViewByViewModel(root));
        service.Close(root);
    });

    [Fact(Explicit = true)]
    public Task ShowDialog_OpenModel_RejectsSynchronousRequest() => session.RunAsync(() =>
    {
        var service = CreateService();
        var owner = new FakeWindowOwner();
        var editor = new FakeWindowDocument("editor", []) { Approve = true };
        service.Show(null, owner);
        service.Show(owner, editor);

        try
        {
            Action show = () => service.ShowDialog(owner, editor);

            Assert.Throws<InvalidOperationException>(show);
        }
        finally
        {
            service.Close(owner);
        }
    });

    [Theory(Explicit = true)]
    [InlineData(false)]
    [InlineData(true)]
    public Task Show_FromWorkerThread_PresentsWindowBeforeCompleting(bool useAsync) => session.RunAsync(async () =>
    {
        var service = CreateService();
        var model = new FakeWindowOwner();

        await Task.Run(async () =>
        {
            if (useAsync)
            {
                await service.ShowAsync(null, model);
            }
            else
            {
                service.Show(null, model);
            }
        }, TestContext.Current.CancellationToken);

        var window = Assert.IsType<Window>(service.DialogManager.FindViewByViewModel(model)?.RefObj);
        try
        {
            Assert.True(window.IsVisible);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact(Explicit = true)]
    public Task Show_UnregisteredOwner_ThrowsOnWorkerThread() => session.RunAsync(async () =>
    {
        var service = CreateService();

        await Task.Run(() =>
        {
            Action show = () => service.Show(new FakeWindowOwner(), new FakeWindowOwner());
            Assert.Throws<InvalidOperationException>(show);
        }, TestContext.Current.CancellationToken);
    });

    // Bind test models to real WPF windows through the same locator used by clients.
    private static DialogService CreateService()
    {
        var locator = new StrongViewLocator();
        locator.Register<FakeWindowOwner, Window>();
        locator.Register<FakeWindowDocument, Window>();
        return new(new DialogManager(locator));
    }

    [Fact(Explicit = true)]
    public Task Loaded_RepeatedSubscription_RemovesOneAtATime() => session.RunAsync(() =>
    {
        var window = new Window();
        var view = new ViewWrapper();
        view.InitializeExisting(new FakeWindowOwner(), window);
        var calls = 0;
        EventHandler handler = (sender, _) =>
        {
            Assert.Same(window, sender);
            calls++;
        };
        view.Loaded += handler;
        view.Loaded += handler;

        window.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
        Assert.Equal(2, calls);

        view.Loaded -= handler;
        window.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
        Assert.Equal(3, calls);

        view.Loaded -= handler;
        window.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
        Assert.Equal(3, calls);
        window.Close();
    });

    [Fact(Explicit = true)]
    public Task GetMainWindow_RegisteredWindow_ReturnsRegisteredWrapper() => session.RunAsync(() =>
    {
        var manager = new DialogManager();
        var model = new FakeWindowOwner();
        var window = new Window();
        var wrapper = new ViewWrapper();
        wrapper.InitializeExisting(model, window);
        using var registration = manager.RegisterView(model, wrapper);
        var app = Application.Current;
        var previous = app.MainWindow;
        try
        {
            app.MainWindow = window;
            var result = manager.GetMainWindow();
            Assert.Same(wrapper, result);
        }
        finally
        {
            app.MainWindow = previous;
            window.Close();
        }
    });

    [Fact(Explicit = true)]
    public Task AsWrapper_OrdinaryDataContext_PreservesContext() => session.RunAsync(() =>
    {
        var context = new object();
        var window = new Window
        {
            DataContext = context
        };
        try
        {
            var wrapper = window.AsWrapper();
            Assert.Same(window, wrapper.Ref);
            Assert.Same(context, window.DataContext);
            Assert.Null(wrapper.ViewModel);
        }
        finally
        {
            window.Close();
        }
    });

    // Observe deferred close continuations after queued dispatcher work.
    private static Task DrainDispatcherAsync() =>
        Dispatcher.CurrentDispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle).Task;
}
