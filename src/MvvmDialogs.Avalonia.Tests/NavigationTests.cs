// ReSharper disable MemberCanBePrivate.Global

using Microsoft.Extensions.Logging;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

public class NavigationTests
{
    public IDialogService DialogService => field ??= new DialogService(DialogManager);

    public DialogManager DialogManager => field ??= new(
        new ViewLocatorBase
        {
            ForceSinglePageNavigation = true
        },
        dispatcher: new ImmediateDispatcher());

    public INavigationManager NavigationManager => DialogManager.NavigationManager!;

    [Fact]
    public void Constructor_CurrentViewNull()
    {
        _ = DialogService;

        Assert.Null(NavigationManager.CurrentView);
    }

    [Fact]
    public void Constructor_LocatorUsesNavigation_CreatesNavigationManager()
    {
        var locator = new Mock<IViewLocator>();
        locator.As<IViewLocatorNavigation>().SetupGet(x => x.UseSinglePageNavigation).Returns(true);

        var manager = new DialogManager(locator.Object, dispatcher: new ImmediateDispatcher());

        Assert.NotNull(manager.NavigationManager);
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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Show_CoveredPageCanBeCollected_FirstViewReleased(bool modal)
    {
        var firstView = ShowSecondPage();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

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
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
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
    public async Task Activate_ModalOwner_LeavesModalInFront()
    {
        var owner = new FirstViewModel();
        var modal = new SecondViewModel();
        DialogService.Show(null, owner);
        var pending = DialogService.ShowDialogAsync(owner, modal);

        NavigationManager.Activate(owner);

        Assert.Same(modal, NavigationManager.CurrentViewModel);
        Assert.True(await NavigationManager.GoBackAsync());
        await pending.WaitAsync(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken);
        Assert.Same(owner, NavigationManager.CurrentViewModel);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [InlineData(null)]
    public async Task ShowDialogAsync_OnClose_ReturnsValueAndRestoresOwner(bool? dialogResult)
    {
        var vm1 = new FirstViewModel();
        var vm2 = new SecondViewModel
        {
            DialogResult = dialogResult
        };

        DialogService.Show(null, vm1);
        var task = DialogService.ShowDialogAsync(vm1, vm2);
        Assert.False(task.IsCompleted);
        vm2.OnRequestClose();
        var result = await task.WaitAsync(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken);

        Assert.Equal(dialogResult, result);
        Assert.Same(vm1, NavigationManager.CurrentView?.DataContext);
    }

    [Fact]
    public async Task ShowDialogAsync_NestedDialogs_CompleteIndependently()
    {
        var vm1 = new FirstViewModel();
        var vm2 = new SecondViewModel();
        var vm3 = new ThirdViewModel();

        DialogService.Show(null, vm1);
        var t1 = DialogService.ShowDialogAsync(vm1, vm2);
        var t2 = DialogService.ShowDialogAsync(vm2, vm3);

        Assert.False(t1.IsCompleted);
        Assert.False(t2.IsCompleted);
        vm3.OnRequestClose();
        await t2.WaitAsync(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken);
        Assert.False(t1.IsCompleted);
        vm2.OnRequestClose();
        await t1.WaitAsync(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken);
        Assert.Same(vm1, NavigationManager.CurrentView?.DataContext);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task Close_ModalWrappedWithExplicitHandler_RespectsBothDecisions(bool handlerVeto, bool modelVeto)
    {
        var owner = new FirstViewModel();
        var modal = new SecondViewModel
        {
            ClosingCancel = modelVeto
        };
        DialogService.Show(null, owner);
        var pending = DialogService.ShowDialogAsync(owner, modal);
        var handlerCalls = 0;
        var closedCalls = 0;
        var shouldClose = !handlerVeto && !modelVeto;
        var wrapper = NavigationManager.CurrentView.AsWrapper(
            NavigationManager,
            _ =>
            {
                handlerCalls++;
                return Task.FromResult(!handlerVeto);
            });
        wrapper.Closed += (_, _) => closedCalls++;

        wrapper.Close();

        Assert.Equal(1, handlerCalls);
        Assert.Equal(shouldClose ? 1 : 0, closedCalls);
        Assert.Equal(shouldClose ? 1 : 0, modal.ClosedRaised);
        Assert.Equal(shouldClose, pending.IsCompleted);
        Assert.Same(shouldClose ? owner : modal, NavigationManager.CurrentViewModel);
        if (shouldClose)
        {
            await pending.WaitAsync(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task ShowDialogAsync_LoadCallbackThrows_RestoresOwner()
    {
        var owner = new FirstViewModel();
        var modal = new LoadingModal();
        DialogService.Show(null, owner);
        var wrapper = new ViewNavigationWrapper(NavigationManager, null);
        wrapper.Initialize(modal, new(typeof(SecondView), () => new SecondView()));
        var ownerView = DialogManager.FindViewByViewModel(owner);

        var show = () => wrapper.ShowDialogAsync(ownerView);

        await Assert.ThrowsAsync<InvalidOperationException>(show);
        Assert.Same(owner, Assert.Single(NavigationManager.History));
        Assert.Same(owner, NavigationManager.CurrentViewModel);
    }

    private class LoadingModal : FirstViewModel, IModalDialogViewModel
    {
        public bool? DialogResult => true;
        public override void OnLoaded() => throw new InvalidOperationException("Load callback failed.");
    }

    [Fact]
    public void ShowDialogAsync_Second_AddToHistory()
    {
        var vm1 = new FirstViewModel();
        var vm2 = new SecondViewModel();

        DialogService.Show(null, vm1);
        var _ = DialogService.ShowDialogAsync(vm1, vm2);

        Assert.Equal(2, NavigationManager.History.Count);
        Assert.Same(vm1, NavigationManager.History[0]);
        Assert.Same(vm2, NavigationManager.History[1]);
    }

    [Fact]
    public async Task ShowDialogAsync_OwnerFirst_ShowFirstAfterClose()
    {
        var vm1 = new FirstViewModel();
        var vm2 = new SecondViewModel();
        var vm3 = new ThirdViewModel();

        DialogService.Show(null, vm1);
        DialogService.Show(null, vm2);
        var task = DialogService.ShowDialogAsync(vm1, vm3);
        vm3.OnRequestClose();
        await task;

        Assert.Same(vm1, NavigationManager.CurrentView?.DataContext);
        Assert.Single(NavigationManager.History);
        Assert.Same(vm1, NavigationManager.History[0]);
    }

    [Fact]
    public async Task Show_AboveModal_PreservesCoveredEditor()
    {
        var owner = new FirstViewModel();
        var modal = new SecondViewModel();
        var editor = new ThirdViewModel();
        DialogService.Show(null, owner);
        _ = DialogService.ShowDialogAsync(owner, modal);
        DialogService.Show(null, editor);

        DialogService.Show(null, new FirstViewModel());
        var wentBack = await NavigationManager.GoBackAsync();

        Assert.True(wentBack);
        Assert.Same(editor, NavigationManager.CurrentViewModel);
        Assert.Equal(
            new INotifyPropertyChanged[]
            {
                owner, modal, editor
            },
            NavigationManager.History);
    }

    [Fact]
    public async Task ShowDialogAsync_AlreadyOpenModeless_RejectsDuplicate()
    {
        var owner = new FirstViewModel();
        var editor = new SecondViewModel();
        DialogService.Show(null, editor);
        DialogService.Show(null, owner);

        var act = () => DialogService.ShowDialogAsync(owner, editor).WaitAsync(TimeSpan.FromSeconds(1));

        await Assert.ThrowsAsync<InvalidOperationException>(act);
        Assert.Equal(
            new INotifyPropertyChanged[]
            {
                editor, owner
            },
            NavigationManager.History);
        Assert.Same(owner, NavigationManager.CurrentViewModel);
    }

    [Fact]
    public void Close_Normal_ClosingClosedRaised()
    {
        var vm1 = new FirstViewModel();
        var vm2 = new SecondViewModel();

        DialogService.Show(null, vm1);
        var _ = DialogService.ShowDialogAsync(vm1, vm2);
        vm2.OnRequestClose();

        Assert.Equal(1, vm2.ClosingRaised);
        Assert.Equal(0, vm2.ClosingAsyncRaised);
        Assert.Equal(1, vm2.ClosedRaised);
    }

    [Fact]
    public void ShowDialogAsync_SynchronousContinuation_ShowsAgain()
    {
        var vm1 = new FirstViewModel();
        var vm2 = new SecondViewModel();
        Task second = null;

        DialogService.Show(null, vm1);
        var first = DialogService.ShowDialogAsync(vm1, vm2);
        first.ContinueWith(
            _ => second = DialogService.ShowDialogAsync(vm1, vm2),
            TaskContinuationOptions.ExecuteSynchronously);
        vm2.OnRequestClose();

        Assert.NotNull(second);
        Assert.False(second.IsCompleted);
        Assert.Same(vm2, NavigationManager.CurrentView?.DataContext);
    }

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
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Assert.False(ownerView.IsAlive);

        NavigationManager.Show(owner, definition);

        Assert.Equal(1, creations);
        Assert.Same(modal, NavigationManager.CurrentViewModel);
        Assert.True(await NavigationManager.GoBackAsync());
        await pending;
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

    [Fact]
    public async Task GoBackAsync_OwnerReplacedBeforeLoad_StillNotifiesModel()
    {
        var owner = new FirstViewModel();
        var modal = new SecondViewModel();
        var observable = (INotifyPropertyChanged)NavigationManager;
        Task pending = null;
        observable.PropertyChanged += ShowModal;

        DialogService.Show(null, owner);

        Assert.Same(modal, NavigationManager.CurrentViewModel);
        Assert.True(await NavigationManager.GoBackAsync());
        await pending;
        Assert.Same(owner, NavigationManager.CurrentViewModel);
        Assert.Equal(1, owner.LoadedCount);

        void ShowModal(object sender, PropertyChangedEventArgs e)
        {
            observable.PropertyChanged -= ShowModal;
            pending = DialogService.ShowDialogAsync(owner, modal);
            DialogService.Show(null, owner);
        }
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
    public void Close_OnlyPage_ClearsCurrentView()
    {
        var vm = new FirstViewModel();

        DialogService.Show(null, vm);
        vm.OnRequestClose();

        Assert.Null(NavigationManager.CurrentView);
        Assert.Empty(NavigationManager.History);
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
    public async Task GoBackAsync_CalledTwiceDuringConfirmation_WaitsForOneDecision()
    {
        var root = new FirstViewModel();
        var approval = new TaskCompletionSource<bool>();
        var confirmations = 0;
        var child = new ViewNavigationWrapper(NavigationManager, ConfirmAsync);
        DialogService.Show(null, root);
        child.Initialize(new SecondViewModel(), new(typeof(SecondView), () => new SecondView()));
        child.Show(null);

        Task<bool> ConfirmAsync(IView _)
        {
            confirmations++;
            return approval.Task;
        }

        var first = NavigationManager.GoBackAsync();
        var second = NavigationManager.GoBackAsync();
        var waitingForApproval = !first.IsCompleted && !second.IsCompleted;
        approval.SetResult(true);
        var results = await Task.WhenAll(first, second).WaitAsync(TestContext.Current.CancellationToken);

        Assert.True(waitingForApproval);
        Assert.All(results, result => Assert.True(result));
        Assert.Equal(1, confirmations);
        Assert.Same(root, Assert.Single(NavigationManager.History));
    }

    [Fact]
    public async Task GoBackAsync_ReenteredFromConfirmation_SharesDecision()
    {
        Task<bool> nested = null;
        var confirmations = 0;
        var child = new SecondViewModel();
        var wrapper = new ViewNavigationWrapper(
            NavigationManager,
            _ =>
            {
                if (++confirmations == 1)
                {
                    nested = NavigationManager.GoBackAsync();
                }
                return Task.FromResult(true);
            });
        DialogService.Show(null, new FirstViewModel());
        wrapper.Initialize(child, new(typeof(SecondView), () => new SecondView()));
        wrapper.Show(null);

        var result = await NavigationManager.GoBackAsync();

        Assert.True(result);
        Assert.True(await nested);
        Assert.Equal(1, confirmations);
        Assert.Single(NavigationManager.History);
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
        var replacement = new ViewNavigationWrapper(NavigationManager, null);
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
    public void GetViewForViewModel_VisibleInstanceOfRepeatedType_ReturnsDisplayedView()
    {
        var visible = new FirstViewModel();
        DialogService.Show(null, new FirstViewModel());
        DialogService.Show(null, visible);

        var view = NavigationManager.GetViewForViewModel(visible);

        Assert.Same(NavigationManager.CurrentView, view);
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
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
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
        var logger = new Mock<ILogger<DialogManager>>();
        var manager = new DialogManager(
            new ViewLocatorBase
            {
                ForceSinglePageNavigation = true
            },
            logger: logger.Object,
            dispatcher: new ImmediateDispatcher());
        var service = new DialogService(manager);
        var navigation = manager.NavigationManager!;
        var covered = new FirstViewModel();
        var creations = 0;
        var coveredView = ShowAndCover();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Assert.False(coveredView.IsAlive);

        var closed = service.Close(covered);

        Assert.True(closed);
        Assert.DoesNotContain(covered, navigation.History);
        Assert.Equal(1, creations);
        var logEntries = logger.Invocations
            .Where(x => x.Method.Name == nameof(ILogger.Log))
            .Select(x => x.Arguments[2])
            .OfType<IReadOnlyList<KeyValuePair<string, object>>>();
        var closeLog = Assert.Single(
            logEntries,
            entry => entry.Any(pair => pair.Key == "{OriginalFormat}" &&
                                       Equals(pair.Value, "Close View: {View}; ViewModel: {ViewModel}")));
        Assert.Contains(new("View", typeof(FirstView)), closeLog);
        Assert.Contains(new("ViewModel", typeof(FirstViewModel)), closeLog);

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
    public void Show_ExistingModelWithSameViewType_ReusesView()
    {
        var model = new FirstViewModel();
        DialogService.Show(null, model);
        var view = NavigationManager.CurrentView;

        DialogService.Show(null, model);

        Assert.Same(view, NavigationManager.CurrentView);
    }

    [Fact]
    public async Task Show_ModalOwner_LeavesModalInFront()
    {
        var owner = new FirstViewModel();
        var modal = new SecondViewModel();
        DialogService.Show(null, owner);
        var pending = DialogService.ShowDialogAsync(owner, modal);

        DialogService.Show(null, owner);

        Assert.Same(modal, NavigationManager.CurrentViewModel);
        Assert.True(await NavigationManager.GoBackAsync());
        await pending.WaitAsync(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken);
        Assert.Same(owner, NavigationManager.CurrentViewModel);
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
    public async Task Close_OwnerOfNestedModals_CancelsOwnedDialogs(bool wrapOwner)
    {
        var owner = new FirstViewModel();
        var modal = new SecondViewModel();
        DialogService.Show(null, owner);
        var ownerView = wrapOwner
            ? NavigationManager.CurrentView.AsWrapper(NavigationManager, _ => Task.FromResult(true))
            : DialogManager.FindViewByViewModel(owner);
        var dialog = new ViewNavigationWrapper(NavigationManager, DialogManager.ConfirmViewClosingAsync);
        dialog.Initialize(modal, new(typeof(SecondView), () => new SecondView()));
        var first = dialog.ShowDialogAsync(ownerView);
        var second = DialogService.ShowDialogAsync(modal, new ThirdViewModel());

        NavigationManager.Close(owner);

        Assert.True(first.IsCanceled);
        Assert.True(second.IsCanceled);
        Assert.Empty(NavigationManager.History);
        Assert.False(await NavigationManager.GoBackAsync());
    }

    [Fact]
    public async Task Close_IntermediatePageCallbackThrows_CompletesRemovedDialog()
    {
        var owner = new FirstViewModel();
        var middle = new ThrowingCloseViewModel();
        var modal = new SecondViewModel();
        var definition = new ViewDefinition(typeof(FirstView), () => new FirstView());
        NavigationManager.Show(owner, definition);
        NavigationManager.Show(middle, definition);
        var pending = NavigationManager.ShowDialogAsync(modal, definition, owner);

        var act = () => NavigationManager.Close(modal);

        Assert.Throws<InvalidOperationException>(act);
        Assert.True(pending.IsCompletedSuccessfully);
        Assert.Same(owner, Assert.Single(NavigationManager.History));
        await pending;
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
}
