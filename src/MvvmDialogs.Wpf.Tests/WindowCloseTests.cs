namespace HanumanInstitute.MvvmDialogs.Wpf.Tests;

/// <summary>
/// Observes WPF window lifetimes through the library's close entry points.
/// </summary>
public class WindowCloseTests(WpfSession session) : IClassFixture<WpfSession>
{
    /// <summary>
    /// Exercises a recursive veto and retry through both close entry points.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task Close_GrandchildDeclines_StopsUntilRetry(bool native) => session.RunAsync(async () =>
    {
        var service = CreateService();
        var log = new List<string>();
        var root = new Owner();
        var parent = new Owner();
        var first = new Document("first", log)
        {
            Approve = true
        };
        var second = new Document("second", log);
        service.Show(null, root);
        service.Show(root, parent);
        service.Show(parent, first);
        service.Show(parent, second);
        var rootWindow = (Window)service.DialogManager.FindViewByViewModel(root)!.RefObj;

        RequestClose();
        await DrainDispatcherAsync();

        Assert.Equal(["ask first", "close first", "ask second"], log);
        Assert.Null(service.DialogManager.FindViewByViewModel(first));
        Assert.NotNull(service.DialogManager.FindViewByViewModel(second));
        Assert.NotNull(service.DialogManager.FindViewByViewModel(parent));
        Assert.True(rootWindow.IsVisible);

        log.Clear();
        second.Approve = true;

        RequestClose();
        await DrainDispatcherAsync();

        Assert.Equal(["ask second", "close second"], log);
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

    /// <summary>
    /// Checks that a native veto still stops closure after a view model approves.
    /// </summary>
    [Fact]
    public Task Close_ChildNativeHandlerVetoes_LeavesOwnerOpen() => session.RunAsync(async () =>
    {
        var service = CreateService();
        var log = new List<string>();
        var root = new Owner();
        var child = new Document("child", log)
        {
            Approve = true
        };
        service.Show(null, root);
        service.Show(root, child);
        var childWindow = (Window)service.DialogManager.FindViewByViewModel(child)!.RefObj;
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

    /// <summary>
    /// Exercises the coordinated close while WPF runs its synchronous modal dispatcher frame.
    /// </summary>
    [Fact]
    public Task ShowDialog_ModalOwnerCloses_ReturnsAfterApprovedChild() => session.RunAsync(() =>
    {
        var service = CreateService();
        var log = new List<string>();
        var root = new Owner();
        var modal = new Document("modal", log)
        {
            Approve = true
        };
        var child = new Document("child", log)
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
        Assert.True(close.Task.IsCompletedSuccessfully);
        Assert.Equal(["ask child", "close child", "ask modal", "close modal"], log);
        Assert.NotNull(service.DialogManager.FindViewByViewModel(root));
        service.Close(root);
        return Task.CompletedTask;
    });

    // Bind test models to real WPF windows through the same locator used by clients.
    private static DialogService CreateService()
    {
        var locator = new StrongViewLocator();
        locator.Register<Owner, Window>();
        locator.Register<Document, Window>();
        return new(new DialogManager(locator));
    }

    // Let continuations posted by deferred closing run before observing window lifetimes.
    [Fact]
    public Task Loaded_RepeatedSubscription_RemovesOneAtATime() => session.RunAsync(() =>
    {
        var window = new Window();
        var view = new ViewWrapper();
        view.InitializeExisting(new Owner(), window);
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
        return Task.CompletedTask;
    });

    [Fact]
    public Task GetMainWindow_RegisteredWindow_ReturnsRegisteredWrapper() => session.RunAsync(() =>
    {
        var manager = new DialogManager();
        var model = new Owner();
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
        return Task.CompletedTask;
    });

    [Fact]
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
        return Task.CompletedTask;
    });

    private static Task DrainDispatcherAsync() =>
        Dispatcher.CurrentDispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle).Task;

    private class Owner : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged { add { } remove { } }
    }

    private class Document(string name, List<string> log) : Owner, IViewClosing, IViewClosed, IModalDialogViewModel
    {
        public bool Approve { get; set; }

        public bool? DialogResult => Approve;

        public void OnClosing(CancelEventArgs e) => e.Cancel = true;

        public Task OnClosingAsync(CancelEventArgs e)
        {
            log.Add($"ask {name}");
            e.Cancel = !Approve;
            return Task.CompletedTask;
        }

        public void OnClosed() => log.Add($"close {name}");
    }
}
