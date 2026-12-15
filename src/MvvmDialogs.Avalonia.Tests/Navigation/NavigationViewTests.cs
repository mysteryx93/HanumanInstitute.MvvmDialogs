namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

public class NavigationViewTests : NavigationTestBase
{
    [Fact]
    public void GetViewForViewModel_OtherInstance_KeepsVisibleDataContext()
    {
        var shown = new FirstViewModel();
        var other = new FirstViewModel();

        DialogService.Show(null, shown);
        var visible = NavigationManager.CurrentView;
        _ = NavigationManager.GetViewForViewModel(other);

        Assert.Same(shown, visible!.DataContext);
        Assert.Same(visible, NavigationManager.CurrentView);
    }

    [Fact]
    public void GetViewForViewModel_VisibleInstanceOfRepeatedType_ReturnsDisplayedView()
    {
        var visible = new FirstViewModel();
        DialogService.Show(null, new FirstViewModel());
        DialogService.Show(null, visible);

        var view = NavigationManager.GetViewForViewModel(visible);

        Assert.Same(NavigationManager.CurrentView, view);
    }

    [Fact]
    public void FindViewByViewModel_ClosedViewOfSameTypeCached_ReturnsNull()
    {
        var owner = new FirstViewModel();
        DialogService.Show(null, owner);
        var cachedView = NavigationManager.CurrentView;
        NavigationManager.Close(owner);

        var result = DialogManager.FindViewByViewModel(new FirstViewModel());

        Assert.Null(result);
        GC.KeepAlive(cachedView);
    }

    [Fact]
    public void FindViewByViewModel_AssignedControl_ReturnsVisibleOwner()
    {
        var model = new FirstViewModel();
        var assigned = new FirstView
        {
            DataContext = model
        };
        DialogService.Show(null, model);
        NavigationManager.CurrentView = assigned;

        var owner = DialogManager.FindViewByViewModel(model);

        Assert.Same(assigned, owner.RefObj);
    }

    [Fact]
    public void Show_ExistingModelWithSameViewType_ReusesView()
    {
        var model = new FirstViewModel();
        DialogService.Show(null, model);
        var view = NavigationManager.CurrentView;

        DialogService.Show(null, model);

        Assert.Same(view, NavigationManager.CurrentView);
    }

    [Fact]
    public void Show_ExistingModelWithDifferentViewType_UsesNewView()
    {
        var model = new FirstViewModel();
        DialogService.Show(null, model);

        NavigationManager.Show(model, new(typeof(SecondView), () => new SecondView()));

        Assert.IsType<SecondView>(NavigationManager.CurrentView);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Show_CoveredPageCanBeCollected_FirstViewReleased(bool modal)
    {
        var firstView = ShowSecondPage();
        CollectViews();

        Assert.False(firstView.IsAlive);

        [MethodImpl(MethodImplOptions.NoInlining)]
        WeakReference ShowSecondPage()
        {
            var first = new FirstViewModel();
            var second = new SecondViewModel();
            DialogService.Show(null, first);
            var result = new WeakReference(NavigationManager.CurrentView);
            if (modal)
            {
                _ = DialogService.ShowDialogAsync(first, second);
            }
            else
            {
                DialogService.Show(null, second);
            }
            return result;
        }
    }

    [Fact]
    public async Task GoBackAsync_CoveredViewsCollected_RebuildsEachWithItsOriginalModel()
    {
        var first = new FirstViewModel();
        var second = new FirstViewModel();
        var creations = 0;
        var definition = new ViewDefinition(
            typeof(FirstView),
            () =>
            {
                creations++;
                return new FirstView();
            });
        var firstView = ShowPage(first);
        var secondView = ShowPage(second);
        DialogService.Show(null, new ThirdViewModel());
        CollectViews();
        Assert.False(firstView.IsAlive);
        Assert.False(secondView.IsAlive);

        Assert.True(await NavigationManager.GoBackAsync());
        Assert.Same(second, NavigationManager.CurrentView.DataContext);
        Assert.Equal(3, creations);

        Assert.True(await NavigationManager.GoBackAsync());
        Assert.Same(first, NavigationManager.CurrentView.DataContext);
        Assert.Equal(4, creations);
        Assert.Equal(1, first.LoadedCount);
        Assert.Equal(1, second.LoadedCount);

        [MethodImpl(MethodImplOptions.NoInlining)]
        WeakReference ShowPage(FirstViewModel model)
        {
            NavigationManager.Show(model, definition);
            return new WeakReference(NavigationManager.CurrentView);
        }
    }

    [Fact]
    public async Task Show_CollectedModalOwner_DefersRecreation()
    {
        var owner = new FirstViewModel();
        var modal = new SecondViewModel();
        var creations = 0;
        var definition = new ViewDefinition(
            typeof(FirstView),
            () =>
            {
                creations++;
                return new FirstView();
            });
        var ownerView = ShowOwner();
        var pending = DialogService.ShowDialogAsync(owner, modal);
        CollectViews();
        Assert.False(ownerView.IsAlive);

        NavigationManager.Show(owner, definition);

        Assert.Equal(1, creations);
        Assert.Same(modal, NavigationManager.CurrentViewModel);
        Assert.True(await NavigationManager.GoBackAsync());
        await pending.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Equal(2, creations);
        Assert.Same(owner, NavigationManager.CurrentViewModel);
        Assert.Equal(1, owner.LoadedCount);

        [MethodImpl(MethodImplOptions.NoInlining)]
        WeakReference ShowOwner()
        {
            NavigationManager.Show(owner, definition);
            return new WeakReference(NavigationManager.CurrentView);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ViewLookup_CoveredViewCollected_RecreatesView(bool useDialogManager)
    {
        var covered = new FirstViewModel();
        var creations = 0;
        var definition = new ViewDefinition(
            typeof(FirstView),
            () =>
            {
                creations++;
                return new FirstView();
            });
        var original = ShowAndCover();
        CollectViews();
        Assert.False(original.IsAlive);
        Assert.Equal(1, creations);

        var view = useDialogManager ? DialogManager.FindViewByViewModel(covered)?.RefObj : NavigationManager.GetViewForViewModel(covered);

        Assert.Equal(2, creations);
        Assert.Same(covered, Assert.IsType<FirstView>(view).DataContext);
        Assert.IsType<SecondViewModel>(NavigationManager.CurrentViewModel);

        [MethodImpl(MethodImplOptions.NoInlining)]
        WeakReference ShowAndCover()
        {
            NavigationManager.Show(covered, definition);
            var shown = new WeakReference(NavigationManager.CurrentView);
            DialogService.Show(null, new SecondViewModel());
            return shown;
        }
    }

    [Fact]
    public void Close_CollectedCoveredView_LogsTypeWithoutRecreatingControl()
    {
        var logger = new FakeLogger<DialogManager>();
        var manager = CreateManager(logger);
        var service = new DialogService(manager);
        var navigation = manager.Navigations[0];
        var covered = new FirstViewModel();
        var creations = 0;
        var coveredView = ShowAndCover();
        CollectViews();
        Assert.False(coveredView.IsAlive);

        var closed = service.Close(covered);

        Assert.True(closed);
        Assert.DoesNotContain(covered, navigation.History);
        Assert.Equal(1, creations);
        var closeLog = Assert.Single(logger.WithEvent(6));
        Assert.Equal(typeof(FirstView), closeLog.Values["ViewType"]);
        Assert.Equal(typeof(FirstViewModel), closeLog.Values["ViewModelType"]);

        [MethodImpl(MethodImplOptions.NoInlining)]
        WeakReference ShowAndCover()
        {
            navigation.Show(
                covered,
                new(
                    typeof(FirstView),
                    () =>
                    {
                        creations++;
                        return new FirstView();
                    }));
            var view = new WeakReference(navigation.CurrentView);
            service.Show(null, new SecondViewModel());
            return view;
        }
    }

    private static void CollectViews()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }
}
