namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

public class NavigationTests : NavigationTestBase
{
    [Fact]
    public void Constructor_CurrentViewNull()
    {
        Assert.Null(NavigationManager.CurrentView);
    }

    [Fact]
    public void Constructor_LocatorUsesNavigation_CreatesNavigationManager()
    {
        var locator = new Mock<IViewLocator>();
        locator.As<IViewLocatorNavigation>().SetupGet(x => x.UseSinglePageNavigation).Returns(true);
        locator.Setup(x => x.Locate(It.IsAny<NavigationManager>())).Throws(new TypeLoadException("No layout."));

        var manager = new DialogManager(locator.Object, dispatcher: new FakeImmediateDispatcher());

        Assert.Null(Assert.Single(manager.Navigations).View);
    }

    [Fact]
    public void LocateNavigationView_LayoutAssemblyCannotLoad_ReportsFailure()
    {
        var locator = new ViewLocatorBase(typeof(FakeDialogModel).Assembly);
        var manager = new DialogManager(locator, dispatcher: new FakeImmediateDispatcher());
        var navigation = new NavigationManager();

        Action locate = () => manager.LocateNavigationView(navigation);

        var failure = Assert.ThrowsAny<TypeLoadException>(locate);
        Assert.Contains("MvvmDialogs.Tests.UnavailableNavigationLayout", failure.Message);
        Assert.IsType<System.IO.FileNotFoundException>(failure.InnerException);
    }

    [Fact]
    public void Show_First_CurrentViewSet()
    {
        var vm = new FirstViewModel();

        DialogService.Show(null, vm);

        Assert.NotNull(NavigationManager.CurrentView);
        Assert.Equal(vm, NavigationManager.CurrentView.DataContext);
    }

    [Fact]
    public async Task ShowAsync_NewWindowInSingleView_ThrowsAndKeepsHistory()
    {
        var first = new FirstViewModel();
        DialogService.Show(null, first);

        await Assert.ThrowsAsync<NotSupportedException>(() => DialogService.ShowAsync(null, new SecondViewModel(),
            NavigationAction.NewWindow, TestContext.Current.CancellationToken));

        Assert.Equal([first], NavigationManager.History);
    }

    [Fact]
    public void GetMainWindow_Navigation_ReturnsCurrentPage()
    {
        var vm = new FirstViewModel();
        DialogService.Show(null, vm);

        Assert.Same(DialogManager.FindViewByViewModel(vm), DialogManager.GetMainWindow());
    }

    [Fact]
    public void StackShow_NewWindow_Throws()
    {
        _ = DialogService;
        var page = NavigationManager.CreateWrapper();
        page.Initialize(new FirstViewModel(), new ViewDefinition(typeof(FirstView), () => new FirstView()));

        Assert.Throws<NotSupportedException>(() => NavigationManager.Stack.Show(page, NavigationAction.NewWindow));
        Assert.Empty(NavigationManager.History);
    }

    [Fact]
    public void Show_Second_UpdatesHistoryAndCurrentView()
    {
        var vm1 = new FirstViewModel();
        var vm2 = new SecondViewModel();

        DialogService.Show(null, vm1);
        DialogService.Show(null, vm2);

        Assert.Equal(2, NavigationManager.History.Count);
        Assert.Same(vm1, NavigationManager.History[0]);
        Assert.Same(vm2, NavigationManager.History[1]);
        Assert.Same(vm2, NavigationManager.CurrentViewModel);
    }

    [Fact]
    public void Show_FirstSecondFirst_HistoryContainsSecondFirst()
    {
        var vm1 = new FirstViewModel();
        var vm2 = new SecondViewModel();

        DialogService.Show(null, vm1);
        DialogService.Show(null, vm2);
        DialogService.Show(null, vm1);

        Assert.Equal(2, NavigationManager.History.Count);
        Assert.Same(vm2, NavigationManager.History[0]);
        Assert.Same(vm1, NavigationManager.History[1]);
    }

    [Fact]
    public void Show_CloseSecond_CurrentViewSet()
    {
        var vm1 = new FirstViewModel();
        var vm2 = new SecondViewModel();

        DialogService.Show(null, vm1);
        DialogService.Show(null, vm2);
        vm2.OnRequestClose();

        Assert.NotNull(NavigationManager.CurrentView);
        Assert.Equal(vm1, NavigationManager.CurrentView.DataContext);
    }

    [Fact]
    public void Show_ViewCreationThrows_PreservesCurrentPageAndHistory()
    {
        var root = new FirstViewModel();
        var child = new SecondViewModel();
        var definition = new ViewDefinition(typeof(SecondView), () => throw new InvalidOperationException());
        DialogService.Show(null, root);
        var act = () => NavigationManager.Show(child, definition);

        Assert.Throws<InvalidOperationException>(act);
        Assert.Same(root, Assert.Single(NavigationManager.History));
        Assert.Same(root, NavigationManager.CurrentView?.DataContext);
    }

    [Fact]
    public void Show_ReplacementLoadThrows_PreservesOpenPage()
    {
        var model = new FirstViewModel();
        DialogService.Show(null, model);
        var original = NavigationManager.CurrentView;
        var replacement = new ViewNavigationWrapper(NavigationManager);
        replacement.Initialize(model, new(typeof(SecondView), () => new SecondView()));
        replacement.Loaded += (_, _) => throw new InvalidOperationException();
        var show = () => replacement.Show(null);

        Assert.Throws<InvalidOperationException>(show);

        Assert.Same(original, NavigationManager.CurrentView);
        Assert.Same(model, Assert.Single(NavigationManager.History));
        Assert.Equal(0, model.ClosedCount);
        model.OnRequestClose();
        Assert.Equal(1, model.ClosedCount);
    }

    [Fact]
    public void Show_ReshownViewModel_NotifiesAgainOnlyAfterClose()
    {
        var viewModel = new FirstViewModel();
        DialogService.Show(null, viewModel);
        DialogService.Show(null, viewModel);
        Assert.Equal(1, viewModel.LoadedCount);

        viewModel.OnRequestClose();

        Assert.Equal(1, viewModel.ClosedCount);
        DialogService.Show(null, viewModel);
        Assert.Equal(2, viewModel.LoadedCount);
    }

    [Fact]
    public void Activate_AlreadyActive_CurrentViewRemainsSame()
    {
        var vm1 = new FirstViewModel();

        DialogService.Show(null, vm1);
        vm1.OnRequestActivate();

        Assert.Same(vm1, NavigationManager.CurrentView?.DataContext);
        Assert.Single(NavigationManager.History);
    }

    [Fact]
    public void Activate_FirstSecondFirst_CurrentViewFirst()
    {
        var vm1 = new FirstViewModel();
        var vm2 = new SecondViewModel();

        DialogService.Show(null, vm1);
        DialogService.Show(null, vm2);
        vm1.OnRequestActivate();

        Assert.Same(vm1, NavigationManager.CurrentView?.DataContext);
        Assert.Equal(2, NavigationManager.History.Count);
        Assert.Same(vm2, NavigationManager.History[0]);
        Assert.Same(vm1, NavigationManager.History[1]);
    }

    [Fact]
    public void Activate_LastPageIsCoveredByAssignedView_RestoresLastPage()
    {
        var first = new FirstViewModel();
        var second = new SecondViewModel();
        DialogService.Show(null, first);
        var firstView = NavigationManager.CurrentView;
        DialogService.Show(null, second);
        NavigationManager.CurrentView = firstView;

        var activated = NavigationManager.Activate(second);

        Assert.True(activated);
        Assert.Same(second, NavigationManager.CurrentViewModel);
        Assert.True(NavigationManager.CanGoBack);
    }

    [Fact]
    public void Close_Normal_ClosingClosedRaised()
    {
        var vm1 = new FirstViewModel();
        var vm2 = new SecondViewModel();

        DialogService.Show(null, vm1);
        _ = DialogService.ShowDialogAsync(vm1, vm2);
        vm2.OnRequestClose();

        Assert.Equal(1, vm2.ClosingRaised);
        Assert.Equal(0, vm2.ClosingAsyncRaised);
        Assert.Equal(1, vm2.ClosedRaised);
    }

    [Fact]
    public void Close_OnlyPage_ClearsCurrentView()
    {
        var vm = new FirstViewModel();

        DialogService.Show(null, vm);
        vm.OnRequestClose();

        Assert.Null(NavigationManager.CurrentView);
        Assert.Empty(NavigationManager.History);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Close_EarlierPage_DisplaysRemainingPage(bool displayEarlierPage)
    {
        var first = new FirstViewModel();
        var second = new SecondViewModel();
        DialogService.Show(null, first);
        var earlierView = NavigationManager.CurrentView;
        DialogService.Show(null, second);
        if (displayEarlierPage)
        {
            NavigationManager.CurrentView = earlierView;
        }

        first.OnRequestClose();

        Assert.Same(second, NavigationManager.CurrentViewModel);
        Assert.Same(second, Assert.Single(NavigationManager.History));
        Assert.Equal(0, second.ClosedRaised);
    }

    [Fact]
    public async Task GoBackAsync_WithoutCurrentView_LeavesHistoryIntact()
    {
        var first = new FirstViewModel();
        var second = new SecondViewModel();
        DialogService.Show(null, first);
        DialogService.Show(null, second);
        NavigationManager.CurrentView = null;

        var popped = await NavigationManager.GoBackAsync();

        Assert.False(popped);
        Assert.Equal(2, NavigationManager.History.Count);
    }

    [Fact]
    public async Task GoBackAsync_RootPage_Stays()
    {
        var vm = new FirstViewModel();

        DialogService.Show(null, vm);
        var went = await NavigationManager.GoBackAsync();

        Assert.False(went);
        Assert.False(NavigationManager.CanGoBack);
        Assert.Same(vm, NavigationManager.CurrentView?.DataContext);
    }

    [Fact]
    public async Task GoBackAsync_RegisteredDialog_LogsDismissal()
    {
        var logger = new FakeLogger<DialogManager>();
        var manager = CreateManager(logger);
        var navigation = manager.Navigations[0];
        var dialog = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var run = navigation.CancellableActions.RunAsync(() => dialog.Task, () => dialog.SetResult(0));

        var dismissed = await navigation.GoBackAsync();
        await run.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.True(dismissed);
        Assert.Single(logger.WithEvent(31));
    }
}
