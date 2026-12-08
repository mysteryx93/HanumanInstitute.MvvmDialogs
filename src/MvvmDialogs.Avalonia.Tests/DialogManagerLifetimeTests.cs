namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

public class DialogManagerLifetimeTests
{
    [Fact]
    public async Task ShowAsync_WithOwner_ShowsViewWithResolvedOwner()
    {
        var manager = CreateManager();
        var owner = new FakeView();
        var window = new FakeView();
        manager.OwnerView = owner;
        manager.CreatedDialog = window;
        var destination = new FirstViewModel();

        await manager.ShowAsync(new FirstViewModel(), destination, new ShowOptions(), TestContext.Current.CancellationToken);

        Assert.Same(destination, window.ViewModel);
        Assert.Same(owner, manager.RegisteredOwner);
    }

    [Fact]
    public void Show_WithOwner_RegistersViewWithResolvedOwner()
    {
        var manager = CreateManager();
        manager.CreatedDialog = new FakeView();
        manager.OwnerView = new FakeView();

        manager.Show(new FirstViewModel(), new SecondViewModel());

        Assert.Same(manager.OwnerView, manager.RegisteredOwner);
    }

    [Fact]
    public async Task ShowDialogAsync_WithOwner_RegistersViewWithResolvedOwner()
    {
        var manager = CreateManager();
        manager.CreatedDialog = new FakeView();
        manager.OwnerView = new FakeView();

        await manager.ShowDialogAsync(new FirstViewModel(), new SecondViewModel());

        Assert.Same(manager.OwnerView, manager.RegisteredOwner);
    }

    [Fact]
    public void RegisterView_WhenSubscriptionThrows_DetachesEarlierHandler()
    {
        var manager = CreateManager();
        var viewModel = new RegistrationProbe();
        var dialog = new FakeView();

        var register = () => manager.RegisterView(viewModel, dialog);

        Assert.Throws<InvalidOperationException>(register);
        viewModel.OnRequestClose();
        Assert.Equal(0, dialog.CloseCount);
    }

    [Fact]
    public async Task RegisterView_WhenWindowSubscriptionThrows_AllowsRetry()
    {
        await using var ui = new HeadlessSession();
        await ui.Run(() =>
        {
            var manager = new DialogManager();
            var viewModel = new RegistrationProbe();
            var dialog = new ViewWrapper();
            dialog.InitializeExisting(viewModel, new Window());

            Assert.Throws<InvalidOperationException>(() => manager.RegisterView(viewModel, dialog));
            viewModel.FailSubscription = false;
            using var registration = manager.RegisterView(viewModel, dialog);
        });
    }

    // Throws after the manager has subscribed to RequestClose.
    private class RegistrationProbe : FirstViewModel, IActivable
    {
        public bool FailSubscription { get; set; } = true;

        event EventHandler IActivable.RequestActivate
        {
            add
            {
                if (FailSubscription)
                {
                    throw new InvalidOperationException("Subscription failed.");
                }
            }
            remove { }
        }
    }

    [Fact]
    public void RegisterView_RequestClose_ClosesDialog()
    {
        var manager = CreateManager();
        var viewModel = new FirstViewModel();
        var dialog = new FakeView();

        manager.RegisterView(viewModel, dialog);
        viewModel.OnRequestClose();

        Assert.Equal(1, dialog.CloseCount);
    }

    [Fact]
    public void RegisterView_RepeatedLoadEvents_NotifyModelOncePerOpening()
    {
        var manager = CreateManager();
        var model = new FirstViewModel();
        var dialog = new FakeView();
        using var registration = manager.RegisterView(model, dialog);

        dialog.RaiseLoaded();
        dialog.RaiseLoaded();
        Assert.Equal(1, model.LoadedCount);

        dialog.RaiseClosed();
        using var reopened = manager.RegisterView(model, dialog);
        dialog.RaiseLoaded();
        Assert.Equal(2, model.LoadedCount);
    }

    [Fact]
    public void RegisterView_AfterClosed_RequestCloseDoesNotRetainDialog()
    {
        var manager = CreateManager();
        var viewModel = new FirstViewModel();
        var dialog = new FakeView();

        manager.RegisterView(viewModel, dialog);
        dialog.RaiseClosed();
        viewModel.OnRequestClose();

        Assert.Equal(0, dialog.CloseCount);
    }

    [Fact]
    public void RegisterView_AfterClosed_RequestActivateDoesNotRetainDialog()
    {
        var manager = CreateManager();
        var viewModel = new FirstViewModel();
        var dialog = new FakeView();

        manager.RegisterView(viewModel, dialog);
        dialog.RaiseClosed();
        viewModel.OnRequestActivate();

        Assert.Equal(0, dialog.ActivateCount);
    }

    [Fact]
    public void RegisterView_ClosedCallbackThrows_DetachesViewModelRequests()
    {
        var manager = CreateManager();
        var viewModel = new ThrowingCloseViewModel();
        var dialog = new FakeView();
        manager.RegisterView(viewModel, dialog);

        var close = dialog.RaiseClosed;

        Assert.Throws<InvalidOperationException>(close);
        viewModel.OnRequestClose();
        viewModel.OnRequestActivate();
        Assert.Equal(0, dialog.CloseCount);
        Assert.Equal(0, dialog.ActivateCount);
    }

    [Fact]
    public async Task Close_NativeWindowSubscriberThrows_StillNotifiesViewModel()
    {
        await using var ui = new HeadlessSession();
        await ui.Run(() =>
        {
            var manager = new DialogManager();
            var model = new FirstViewModel();
            var view = new ViewWrapper();
            view.InitializeExisting(model, new Window());
            var failure = new InvalidOperationException("Close subscriber failed.");
            Exception reported = null;
            view.Closed += (_, _) => throw failure;
            using var events = manager.RegisterView(model, view);
            Dispatcher.UIThread.UnhandledException += OnUnhandled;
            try
            {
                view.Show(null);
                view.Close();
                Dispatcher.UIThread.RunJobs();
                Assert.Same(failure, reported);
                Assert.Equal(1, model.ClosedCount);
            }
            finally
            {
                Dispatcher.UIThread.UnhandledException -= OnUnhandled;
            }

            void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
            {
                reported = e.Exception;
                e.Handled = true;
            }
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RegisterView_AfterRelease_DoesNotKeepDialogAliveFromViewModel(bool closeView)
    {
        var manager = CreateManager();
        var viewModel = new FirstViewModel();
        var dialogRef = SubscribeAndRelease(manager, viewModel, closeView);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.False(dialogRef.IsAlive);
        // Keep the view model rooted so a surviving RequestClose handler would pin the dialog.
        GC.KeepAlive(viewModel);
        GC.KeepAlive(manager);
    }

    [Fact]
    public void RegisterView_WhenDisposed_RequestCloseDoesNotCloseDialog()
    {
        var manager = CreateManager();
        var viewModel = new FirstViewModel();
        var dialog = new FakeView();

        var events = manager.RegisterView(viewModel, dialog);
        events.Dispose();
        viewModel.OnRequestClose();

        Assert.Equal(0, dialog.CloseCount);
    }

    [Fact]
    public void Show_WhenShowThrows_RequestCloseDoesNotCloseDialog()
    {
        var dialog = new FakeView
        {
            ShowException = new InvalidOperationException("show failed")
        };
        var manager = CreateManager();
        manager.CreatedDialog = dialog;
        var viewModel = new FirstViewModel();

        var ex = Assert.Throws<InvalidOperationException>(() => manager.Show(null, viewModel));

        Assert.Equal("show failed", ex.Message);
        viewModel.OnRequestClose();
        Assert.Equal(0, dialog.CloseCount);
    }

    [Fact]
    public void Show_WhenShowingAndCleanupThrow_PreservesBothErrors()
    {
        var showError = new InvalidOperationException("Show failed.");
        var detachError = new InvalidOperationException("Detach failed.");
        var dialog = new Mock<IView>();
        dialog.Setup(x => x.Show(null)).Throws(showError);
        dialog.SetupRemove(x => x.Closed -= It.IsAny<EventHandler>()).Throws(detachError);
        var manager = CreateManager();
        manager.CreatedDialog = dialog.Object;

        var show = () => manager.Show(null, new FirstViewModel());

        var error = Assert.Throws<AggregateException>(show);
        Assert.Collection(
            error.InnerExceptions,
            original => Assert.Same(showError, original),
            rollback => Assert.Same(detachError, Assert.Single(Assert.IsType<AggregateException>(rollback).InnerExceptions)));
    }

    [Fact]
    public void Show_WhenShowThrows_DoesNotKeepDialogAliveFromViewModel()
    {
        var viewModel = new FirstViewModel();
        var manager = CreateManager();
        var dialogRef = ShowThrowingDialog(manager, viewModel);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.False(dialogRef.IsAlive);
        GC.KeepAlive(viewModel);
        GC.KeepAlive(manager);
    }

    [Fact]
    public async Task ShowDialogAsync_WhenShowThrows_RequestCloseDoesNotCloseDialog()
    {
        var dialog = new FakeView
        {
            ShowException = new InvalidOperationException("show failed")
        };
        var manager = CreateManager();
        manager.CreatedDialog = dialog;
        manager.OwnerView = new FakeView();
        var viewModel = new SecondViewModel();

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => manager.ShowDialogAsync(new FirstViewModel(), viewModel));

        Assert.Equal("show failed", ex.Message);
        viewModel.OnRequestClose();
        Assert.Equal(0, dialog.CloseCount);
    }

    [Fact]
    public void RegisterView_ReusedViewModel_OnlyCurrentDialogReceivesClose()
    {
        var manager = CreateManager();
        var viewModel = new FirstViewModel();
        var first = new FakeView();
        var second = new FakeView();

        manager.RegisterView(viewModel, first);
        first.RaiseClosed();
        manager.RegisterView(viewModel, second);
        viewModel.OnRequestClose();

        Assert.Equal(0, first.CloseCount);
        Assert.Equal(1, second.CloseCount);
    }

    [Fact]
    public async Task ShowFrameworkDialogAsync_WhenFactoryThrows_ClosesDummyOwner()
    {
        var factory = new Mock<IDialogFactory>();
        factory
            .Setup(x => x.ShowDialogAsync(It.IsAny<IView>(), It.IsAny<MessageBoxSettings>()))
            .ThrowsAsync(new InvalidOperationException("dialog failed"));
        var dummy = new FakeView();
        var manager = new FakeDialogManager(factory.Object)
        {
            DummyWindow = dummy
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() => manager.ShowFrameworkDialogAsync(null, new MessageBoxSettings()));

        Assert.Equal(1, dummy.CloseCount);
    }

    [Fact]
    public async Task ShowFrameworkDialogAsync_WhenFactoryCompletes_ClosesDummyOwner()
    {
        var factory = new Mock<IDialogFactory>();
        factory
            .Setup(x => x.ShowDialogAsync(It.IsAny<IView>(), It.IsAny<MessageBoxSettings>()))
            .ReturnsAsync("ok");
        var dummy = new FakeView();
        var manager = new FakeDialogManager(factory.Object)
        {
            DummyWindow = dummy
        };

        var result = await manager.ShowFrameworkDialogAsync(null, new MessageBoxSettings());

        Assert.Equal("ok", result);
        Assert.Equal(1, dummy.CloseCount);
    }

    [Fact]
    public void RegisterView_NestedClose_AllowsOtherView()
    {
        var manager = CreateManager();
        var parentVm = new ClosingProbe();
        var childVm = new ClosingProbe();
        var parent = new FakeView
        {
            ViewModel = parentVm
        };
        var child = new FakeView
        {
            ViewModel = childVm
        };
        var parentArgs = new CancelEventArgs();
        var childArgs = new CancelEventArgs();
        parentVm.OnClosingAction = _ => child.RaiseClosing(childArgs);
        using var parentEvents = manager.RegisterView(parentVm, parent);
        using var childEvents = manager.RegisterView(childVm, child);

        parent.RaiseClosing(parentArgs);

        Assert.False(parentArgs.Cancel);
        Assert.False(childArgs.Cancel);
        Assert.True(child.ClosingConfirmed);
    }

    [Fact]
    public async Task ShowFrameworkDialogAsync_AllowConcurrentChanges_NextDialogCompletes()
    {
        var factory = new Mock<IDialogFactory>();
        var dummy = new FakeView();
        var manager = new FakeDialogManager(factory.Object)
        {
            DummyWindow = dummy
        };
        factory
            .Setup(x => x.ShowDialogAsync(It.IsAny<IView>(), It.IsAny<MessageBoxSettings>()))
            .Returns(() =>
            {
                manager.AllowConcurrentDialogs = true;
                return Task.FromResult<object>("ok");
            });

        await manager.ShowFrameworkDialogAsync(null, new MessageBoxSettings());
        manager.AllowConcurrentDialogs = false;
        var second = manager.ShowFrameworkDialogAsync(null, new MessageBoxSettings());
        var done = await Task.WhenAny(second, Task.Delay(1000, TestContext.Current.CancellationToken));

        Assert.Same(second, done);
        Assert.Equal("ok", await second);
    }

    private static FakeDialogManager CreateManager() =>
        new(new Mock<IDialogFactory>().Object);

    private sealed class ClosingProbe : INotifyPropertyChanged, IViewClosing
    {
        public event PropertyChangedEventHandler PropertyChanged { add { } remove { } }

        public Action<CancelEventArgs> OnClosingAction { get; set; }

        public void OnClosing(CancelEventArgs e) => OnClosingAction?.Invoke(e);

        public Task OnClosingAsync(CancelEventArgs e) => Task.CompletedTask;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference SubscribeAndRelease(FakeDialogManager manager, FirstViewModel viewModel, bool closeView)
    {
        var dialog = new FakeView();
        var registration = manager.RegisterView(viewModel, dialog);
        if (closeView)
        {
            dialog.RaiseClosed();
        }
        else
        {
            registration.Dispose();
        }
        return new WeakReference(dialog);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ShowThrowingDialog(FakeDialogManager manager, FirstViewModel viewModel)
    {
        var dialog = new FakeView
        {
            ShowException = new InvalidOperationException("show failed")
        };
        var dialogRef = new WeakReference(dialog);
        manager.CreatedDialog = dialog;
        try
        {
            manager.Show(null, viewModel);
        }
        catch (InvalidOperationException)
        {
            // expected
        }
        finally
        {
            manager.CreatedDialog = null;
        }

        return dialogRef;
    }
}
