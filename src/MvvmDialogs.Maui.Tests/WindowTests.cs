using IWindow = Microsoft.Maui.IWindow;

namespace HanumanInstitute.MvvmDialogs.Maui.Tests;

public class WindowTests
{
    private StrongViewLocator Locator { get; } = new();
    private Mock<IDispatcher> Dispatcher { get; } = new();
    private DialogManager Manager { get; }

    public WindowTests()
    {
        Locator.Register<FakeDialogModel, ContentView>();
        Manager = new(Locator, dispatcher: Dispatcher.Object);
    }

    [Fact]
    public void CreateWindow_StartupFactory_UsesResolvedRootAndBindsDefaultWindow()
    {
        var root = new FakeDialogModel();
        var service = new DialogService(Manager, type => type == typeof(FakeDialogModel) ? root : null);
        var creator = new DialogWindowCreator<FakeDialogModel>(service);

        var window = creator.CreateWindow(new Application(), null);

        var navigation = Assert.Single(Manager.Navigations);
        Assert.Same(navigation, window.BindingContext);
        Assert.Contains("navigation-window", window.StyleClass);
        Assert.Same(root, Assert.IsType<ContentView>(navigation.CurrentView).BindingContext);
        Assert.Same(navigation, service.GetNavigation(root));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CreateWindow_LayoutAndWindowRegistered_BindsLayoutAndRoutesTransitionToNestedPresenter(bool useFactories)
    {
        if (useFactories)
        {
            Locator.RegisterNavigationLayout<View>(() => new LayoutView());
            Locator.RegisterNavigationWindow<Window>(() => new ShellWindow());
        }
        else
        {
            Locator.RegisterNavigationLayout<LayoutView>();
            Locator.RegisterNavigationWindow<ShellWindow>();
        }
        var transition = new NullTransition();
        var manager = new DialogManager(Locator, dispatcher: Dispatcher.Object, pageTransition: transition);

        var window = manager.CreateWindow(new FakeDialogModel());

        var navigation = Assert.Single(manager.Navigations);
        Assert.IsType<ShellWindow>(window);
        var layout = Assert.IsType<LayoutView>(Assert.IsAssignableFrom<ContentPage>(window.Page).Content);
        Assert.Same(navigation, layout.BindingContext);
        Assert.Same(transition, layout.Presenter.PageTransition);
    }

    [Fact]
    public void CreateWindow_InvalidLayout_ReleasesFailedRegistrationAndAllowsRetry()
    {
        var root = new FakeDialogModel();
        View layout = new Grid();
        Locator.Register<NavigationManager, View>(() => layout);

        Action create = () => Manager.CreateWindow(root);

        Assert.Throws<InvalidOperationException>(create);
        Assert.Empty(Manager.Navigations);
        Assert.Null(Manager.FindViewByViewModel(root));
        layout = new NavigationPresenter();
        var window = Manager.CreateWindow(root);
        Assert.Same(window, Assert.Single(Manager.Navigations).Window);
    }

    [Fact]
    public void CreateWindow_OffThread_RejectsBeforeRegisteringWindow()
    {
        Dispatcher.SetupGet(x => x.IsDispatchRequired).Returns(true);

        Action create = () => Manager.CreateWindow(new FakeDialogModel());

        Assert.Throws<InvalidOperationException>(create);
        Assert.Empty(Manager.Navigations);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Show_DispatchedRequest_ReturnsAfterSetupOrThrowsOnCaller(bool knownOwner)
    {
        var root = new FakeDialogModel();
        var child = new FakeDialogModel();
        var window = (IWindow)Manager.CreateWindow(root);
        window.Created();
        try
        {
            var queued = new TaskCompletionSource<Action>(TaskCreationOptions.RunContinuationsAsynchronously);
            Dispatcher.SetupGet(x => x.IsDispatchRequired).Returns(true);
            Dispatcher.Setup(x => x.Dispatch(It.IsAny<Action>())).Callback<Action>(queued.SetResult).Returns(true);
            var token = TestContext.Current.CancellationToken;

            var worker = Task.Run(() =>
            {
                Manager.Show(knownOwner ? root : new FakeDialogModel(), child);
                return child.Loads;
            }, token);
            var present = await queued.Task.WaitAsync(TimeSpan.FromSeconds(5), token);
            Assert.False(worker.IsCompleted);
            Assert.Equal(0, child.Loads);
            Dispatcher.SetupGet(x => x.IsDispatchRequired).Returns(false);
            present();

            var result = worker.WaitAsync(TimeSpan.FromSeconds(5), token);
            if (knownOwner)
            {
                Assert.Equal(1, await result);
                Assert.Same(child, Manager.GetMainWindow()?.ViewModel);
            }
            else
            {
                await Assert.ThrowsAsync<InvalidOperationException>(() => result);
                Assert.Same(root, Manager.GetMainWindow()?.ViewModel);
            }
        }
        finally
        {
            window.Destroying();
        }
    }

    [Fact]
    public async Task ShowAsync_DispatcherRejectsWork_FaultsWithoutOpeningPage()
    {
        Dispatcher.SetupGet(x => x.IsDispatchRequired).Returns(true);
        Dispatcher.Setup(x => x.Dispatch(It.IsAny<Action>())).Returns(false);
        var service = new DialogService(Manager);

        Func<Task> show = () => service.ShowAsync(null, new FakeDialogModel());

        await Assert.ThrowsAsync<InvalidOperationException>(show);
        Dispatcher.Verify(x => x.Dispatch(It.IsAny<Action>()), Times.Once);
        Assert.Empty(Manager.Navigations);
    }

    [Fact]
    public async Task ShowAsync_TwoWindows_UsesOwnerThenPromotesSurvivingWindow()
    {
        var first = new FakeDialogModel();
        var second = new FakeDialogModel();
        var child = new FakeDialogModel();
        var service = new DialogService(Manager);
        var main = Manager.CreateWindow(first);
        var other = Manager.CreateWindow(second);
        ((IWindow)main).Created();
        ((IWindow)other).Created();

        await service.ShowAsync(second, child, null, TestContext.Current.CancellationToken);

        Assert.Same(first, Manager.GetMainWindow()?.ViewModel);
        Assert.Same(Manager.GetNavigation(second), Manager.GetNavigation(child));
        Assert.Same(child, Manager.Navigations[1].CurrentViewModel);
        ((IWindow)main).Destroying();
        Assert.Null(Manager.GetNavigation(first));
        Assert.Same(child, Manager.GetMainWindow()?.ViewModel);
        Assert.Same(other, Assert.Single(Manager.Navigations).Window);
    }

    [Fact]
    public async Task ShowDialogAsync_WindowDestroyed_CancelsPendingResultAndReleasesPages()
    {
        var root = new FakeDialogModel();
        var child = new FakeDialogModel();
        var window = Manager.CreateWindow(root);
        ((IWindow)window).Created();
        var pending = new DialogService(Manager).ShowDialogAsync(root, child);
        Assert.Same(child, Manager.GetMainWindow()?.ViewModel);

        ((IWindow)window).Destroying();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending.WaitAsync(
            TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Null(window.BindingContext);
        Assert.Empty(Manager.Navigations);
        Assert.Null(Manager.FindViewByViewModel(child));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ShowAsync_DispatchedRequest_ObservesCancellationBeforeOpening(bool cancel)
    {
        var root = new FakeDialogModel();
        var child = new FakeDialogModel();
        var window = (IWindow)Manager.CreateWindow(root);
        window.Created();
        using var cancellation = new System.Threading.CancellationTokenSource();
        Action? queued = null;
        Dispatcher.SetupGet(x => x.IsDispatchRequired).Returns(true);
        Dispatcher.Setup(x => x.Dispatch(It.IsAny<Action>())).Callback<Action>(action => queued = action).Returns(true);

        var pending = Manager.ShowAsync(root, child, NavigationAction.Push, cancellation.Token);

        Assert.False(pending.IsCompleted);
        Assert.Null(Manager.FindViewByViewModel(child));
        if (cancel)
        {
            cancellation.Cancel();
        }
        Dispatcher.SetupGet(x => x.IsDispatchRequired).Returns(false);
        Assert.NotNull(queued);
        queued();
        if (cancel)
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
            Assert.Same(root, Manager.GetMainWindow()?.ViewModel);
            Assert.Null(Manager.FindViewByViewModel(child));
        }
        else
        {
            await pending;
            Assert.Same(child, Manager.GetMainWindow()?.ViewModel);
            Assert.Equal(1, child.Loads);
        }
        window.Destroying();
    }

    private class ShellWindow : Window;

    private class LayoutView : Grid
    {
        public NavigationPresenter Presenter { get; } = new();

        public LayoutView() => Children.Add(Presenter);
    }
}
