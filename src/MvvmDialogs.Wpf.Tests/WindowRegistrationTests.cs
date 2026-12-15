using HanumanInstitute.MvvmDialogs.Tests;
using Moq;

namespace HanumanInstitute.MvvmDialogs.Wpf.Tests;

[Collection(nameof(WpfCollection))]
[Trait("Category", "Integration")]
public class WindowRegistrationTests(WpfSession session)
{
    [Fact(Explicit = true)]
    public Task ShowOpenFileDialog_NoOwner_BorrowsVisibleMainWindow() => session.RunAsync(() =>
    {
        var factory = new FakeSyncDialogFactory();
        var manager = new DialogManager(dialogFactory: factory);
        var service = new DialogService(manager);
        var app = Application.Current;
        var previous = app.MainWindow;
        var main = new Window();
        try
        {
            app.MainWindow = main;
            main.Show();

            using var result = service.ShowOpenFileDialog(null);

            Assert.Same(main, factory.Owner?.RefObj);
            Assert.True(main.IsVisible);
        }
        finally
        {
            app.MainWindow = previous;
            main.Close();
        }
    });

    [Fact(Explicit = true)]
    public Task Show_CustomView_ActivatesAndClosesThroughService() => session.RunAsync(() =>
    {
        var locator = new StrongViewLocator();
        var view = new FakeView();
        locator.RegisterCustom<FakeDialogModel, FakeView>(() => view);
        var service = new DialogService(new DialogManager(locator));
        var model = new FakeDialogModel();
        service.Show(null, model);

        Assert.True(service.Activate(model));
        Assert.True(service.Close(model));

        Assert.Equal(1, view.ActivateCount);
        Assert.Equal(1, view.CloseCount);
        Assert.Null(service.DialogManager.FindViewByViewModel(model));
    });

    [Fact(Explicit = true)]
    public Task RegisterView_DisposedRegistration_ReleasesWindowAndStopsModelRequests() => session.RunAsync(() =>
    {
        var manager = new DialogManager();
        var model = new FakeDialogModel();
        var window = new Window { DataContext = model };
        var original = window.AsWrapper();
        using var registration = manager.RegisterView(model, original);
        window.Show();
        try
        {
            Assert.Same(original, manager.FindViewByViewModel(model));

            registration.Dispose();
            model.Close();

            Assert.True(window.IsVisible);
            var replacement = window.AsWrapper();
            using var next = manager.RegisterView(model, replacement);
            Assert.Same(replacement, manager.FindViewByViewModel(model));
            model.Close();
            Assert.False(window.IsVisible);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact(Explicit = true)]
    public Task Close_WhileDecisionPending_SharesRequestAndAllowsRetryAfterVeto() => session.RunAsync(async () =>
    {
        var approval = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var model = new FakeConfirmingDialogModel { Approval = approval.Task };
        var window = new Window { DataContext = model };
        var manager = new FakeClosingManager();
        var wrapper = window.AsWrapper();
        using var registration = manager.RegisterView(model, wrapper);
        window.Show();
        try
        {
            var pending = manager.CloseAsync(wrapper);
            Assert.False(pending.IsCompleted);
            model.Close();
            window.Close();
            Assert.True(window.IsVisible);
            Assert.Equal(1, model.Confirmations);

            approval.SetResult(false);
            await pending;

            Assert.True(window.IsVisible);
            Assert.Equal(0, model.Closes);
            Assert.False(wrapper.ClosingConfirmed);
            model.Approval = Task.FromResult(true);
            model.Close();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.Equal(2, model.Confirmations);
            Assert.Equal(1, model.Closes);
            Assert.Null(manager.FindViewByViewModel(model));
        }
        finally
        {
            approval.TrySetResult(true);
            registration.Dispose();
            window.Close();
        }
    });

    [Fact(Explicit = true)]
    public Task Close_NativeHandlerVetoesApprovedRetry_AsksAgainOnNextAttempt() => session.RunAsync(async () =>
    {
        var model = new FakeConfirmingDialogModel { Approval = Task.FromResult(true) };
        var window = new Window { DataContext = model };
        var manager = new DialogManager();
        var wrapper = window.AsWrapper();
        using var registration = manager.RegisterView(model, wrapper);
        window.Closing += Veto;
        window.Show();
        try
        {
            model.Close();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

            Assert.True(window.IsVisible);
            Assert.False(wrapper.ClosingConfirmed);
            Assert.Equal(1, model.Confirmations);
            window.Closing -= Veto;
            window.Close();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.Equal(2, model.Confirmations);
            Assert.Equal(1, model.Closes);
            Assert.False(window.IsVisible);
        }
        finally
        {
            window.Closing -= Veto;
            registration.Dispose();
            window.Close();
        }

        static void Veto(object? sender, CancelEventArgs args) => args.Cancel = true;
    });

    [Fact(Explicit = true)]
    public Task ShowAsync_ClosedWindowFromLocator_RollsBackAndAllowsFreshOpening() => session.RunAsync(async () =>
    {
        var model = new FakeConfirmingDialogModel { Approval = Task.FromResult(true) };
        var window = new Window();
        window.Close();
        var locator = new Mock<IViewLocator>();
        locator.Setup(x => x.Locate(model)).Returns(new ViewDefinition(typeof(Window), () => window));
        var manager = new DialogManager(locator.Object);

        Func<Task> show = () => manager.ShowAsync(null, model);

        await Assert.ThrowsAsync<InvalidOperationException>(show);
        Assert.Null(manager.FindViewByViewModel(model));
        window = new Window();
        try
        {
            await show();
            Assert.Same(window, manager.FindViewByViewModel(model)?.GetRef());
            model.Close();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Assert.Equal(1, model.Confirmations);
            Assert.Equal(1, model.Closes);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact(Explicit = true)]
    public Task Win32Window_BeforeAndAfterShow_CapturesPickerOwnerHandleAtAccess() => session.RunAsync(() =>
    {
        var window = new Window();
        var wrapper = window.AsWrapper();
        var initial = wrapper.Win32Window;
        try
        {
            window.Show();

            var owner = wrapper.Win32Window;

            Assert.Equal(IntPtr.Zero, initial.Handle);
            Assert.NotEqual(IntPtr.Zero, owner.Handle);
            Assert.Equal(new System.Windows.Interop.WindowInteropHelper(window).Handle, owner.Handle);
        }
        finally
        {
            window.Close();
        }
    });

    [Theory(Explicit = true)]
    [InlineData(true)]
    [InlineData(false)]
    [InlineData(null)]
    public Task ShowDialogAsync_ModelRequestsClose_ReturnsModelResultAndReleasesWindow(bool? result) =>
        session.RunAsync(async () =>
        {
            var locator = new StrongViewLocator();
            locator.RegisterWindow<FakeDialogModel, Window>();
            var service = new DialogService(new DialogManager(locator));
            var owner = new FakeDialogModel();
            var child = new FakeDialogModel { DialogResult = result };
            await service.ShowAsync(null, owner);
            var parent = service.DialogManager.FindViewByViewModel(owner)!.GetRef();
            try
            {
                var pending = service.ShowDialogAsync(owner, child);
                var close = Dispatcher.CurrentDispatcher.InvokeAsync(() =>
                {
                    var window = service.DialogManager.FindViewByViewModel(child)?.GetRef();
                    var nativeOwner = window?.Owner;
                    child.Close();
                    return nativeOwner;
                }, DispatcherPriority.Background);

                var actual = await pending;

                Assert.Equal(result, actual);
                Assert.Same(parent, await close);
                Assert.Equal(1, child.Loads);
                Assert.Null(service.DialogManager.FindViewByViewModel(child));
                Assert.True(parent!.IsVisible);
            }
            finally
            {
                owner.Close();
            }
        });
}
