namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

/// <summary>
/// Exercises navigation while application binding callbacks change the history.
/// </summary>
public class NavigationStackTests
{
    private readonly Surface _host = new();
    private NavigationStack<Page, object> Stack => _host.Stack;

    [Fact]
    public async Task GoBackAsync_MixedCacheModes_UsesEachPagesRetention()
    {
        var strong = new Page(_host, new FirstViewModel());
        var weak = new Page(_host, new SecondViewModel());
        var uncached = new Page(_host, new ThirdViewModel());
        var strongView = ShowAndTrackView(strong, NavigationCacheMode.StrongCache);
        var weakView = ShowAndTrackView(weak, NavigationCacheMode.WeakCache);
        Stack.Show(uncached, new ShowOptions { CacheView = NavigationCacheMode.NoCache });
        var uncachedView = _host.CurrentView;
        Stack.Show(new Page(_host, new FirstViewModel()));
        CollectViews();

        var weakViewCollected = !weakView.IsAlive;
        await Stack.GoBackAsync();
        var recreatedUncached = _host.CurrentView;
        await Stack.GoBackAsync();
        var revealedWeak = Stack.Current;
        await Stack.GoBackAsync();

        Assert.NotSame(uncachedView, recreatedUncached);
        Assert.True(weakViewCollected);
        Assert.Same(weak, revealedWeak);
        Assert.Same(strongView.Target, _host.CurrentView);
    }

    [Theory]
    [InlineData(NavigationHistoryAction.Replace)]
    [InlineData(NavigationHistoryAction.Reset)]
    public void Show_RetiredPageWithStrongCache_ReleasesItsView(NavigationHistoryAction history)
    {
        var retired = new Page(_host, new FirstViewModel());
        var view = ShowAndTrackView(retired, NavigationCacheMode.StrongCache);
        var next = new Page(_host, new SecondViewModel());

        Stack.Show(next, new ShowOptions { History = history });
        CollectViews();

        Assert.False(view.IsAlive);
        GC.KeepAlive(retired);
    }

    [Fact]
    public void Clear_PageWithStrongCache_ReleasesItsView()
    {
        var retired = new Page(_host, new FirstViewModel());
        var view = ShowAndTrackView(retired, NavigationCacheMode.StrongCache);

        Stack.Clear();
        CollectViews();

        Assert.False(view.IsAlive);
        GC.KeepAlive(retired);
    }

    [Fact]
    public async Task GoBackAsync_PageWithStrongCache_ReleasesItsView()
    {
        var retired = new Page(_host, new SecondViewModel());
        Stack.Show(new Page(_host, new FirstViewModel()));
        var view = ShowAndTrackView(retired, NavigationCacheMode.StrongCache);

        var back = await Stack.GoBackAsync();
        CollectViews();

        Assert.True(back);
        Assert.False(view.IsAlive);
        GC.KeepAlive(retired);
    }

    [Fact]
    public void Show_RewrapStrongCacheAsWeak_ReusesViewWithoutPinningIt()
    {
        var previous = new Page(_host, new FirstViewModel());
        var view = ShowAndTrackView(previous, NavigationCacheMode.StrongCache);
        var replacement = new Page(_host, previous.ViewModel);

        Stack.Show(replacement, new ShowOptions { CacheView = NavigationCacheMode.WeakCache });
        var reusedView = IsCurrentView(view);
        Stack.Show(new Page(_host, new SecondViewModel()));
        CollectViews();

        Assert.True(reusedView);
        Assert.False(view.IsAlive);
        GC.KeepAlive(previous);
        GC.KeepAlive(replacement);
    }

    [Fact]
    public async Task ShowAsync_ResetToModalOwner_CancelsModalAndKeepsOnlyDestination()
    {
        var owner = new Page(_host, new FirstViewModel());
        var modal = new Page(_host, new SecondViewModel());
        var destination = new Page(_host, owner.ViewModel);
        Stack.Show(new Page(_host, new ThirdViewModel()));
        Stack.Show(owner);
        var result = Stack.ShowDialogAsync(modal, owner);

        await Stack.ShowAsync(destination, modal, new ShowOptions { History = NavigationHistoryAction.Reset }, CancellationToken.None);

        Assert.Same(destination, Stack.Current);
        Assert.Same(destination.ViewModel, Assert.Single(Stack.History));
        Assert.False(Stack.CanPop);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => result);
    }

    [Fact]
    public async Task ShowAsync_ResetDestinationFailsToLoad_PreservesHistoryAndModalOwner()
    {
        var owner = new Page(_host, new FirstViewModel());
        var modal = new Page(_host, new SecondViewModel());
        var destination = new Page(_host, owner.ViewModel);
        destination.Loaded += (_, _) => throw new InvalidOperationException("Cannot load the destination.");
        Stack.Show(owner);
        var result = Stack.ShowDialogAsync(modal, owner);

        var show = () => Stack.ShowAsync(destination, modal, new ShowOptions { History = NavigationHistoryAction.Reset }, CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(show);
        Assert.Equal([owner.ViewModel, modal.ViewModel], Stack.History);
        Assert.Same(owner, modal.Owner);
        Assert.Same(modal, Stack.Current);
        Assert.False(result.IsCompleted);
    }

    [Fact]
    public async Task ShowAsync_ResetCanceledBeforeHandoff_PreservesHistory()
    {
        var surface = new TransitionSurface();
        var first = new Page(surface, new FirstViewModel());
        var second = new Page(surface, new SecondViewModel());
        var destination = new Page(surface, new ThirdViewModel());
        surface.Stack.Show(first);
        surface.Stack.Show(second);
        using var cancellation = new CancellationTokenSource();
        var options = new ShowOptions { History = NavigationHistoryAction.Reset };
        var show = surface.Stack.ShowAsync(destination, second, options, cancellation.Token);

        cancellation.Cancel();
        surface.Release();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => show);
        Assert.Equal([first.ViewModel, second.ViewModel], surface.Stack.History);
        Assert.Same(second, surface.Stack.Current);
    }

    // Keeps the view local out of the caller's stack frame during collection checks.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private WeakReference ShowAndTrackView(Page page, NavigationCacheMode cache)
    {
        Stack.Show(page, new ShowOptions { CacheView = cache });
        return new WeakReference(_host.CurrentView);
    }

    // Compares the views without retaining the weak target in the caller.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private bool IsCurrentView(WeakReference view) => ReferenceEquals(view.Target, _host.CurrentView);

    // Collects views after any finalizers release their references.
    private static void CollectViews()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    [Fact]
    public async Task ShowDialogAsync_AlreadyOpenPage_PreservesFirstResult()
    {
        var owner = new Page(_host, new FirstViewModel());
        var modal = new Page(_host, new SecondViewModel());
        Stack.Show(owner);
        var first = Stack.ShowDialogAsync(modal, owner);

        Action act = () => { _ = Stack.ShowDialogAsync(modal, owner); };

        Assert.Throws<InvalidOperationException>(act);
        Stack.Clear();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
    }

    [Fact]
    public async Task Show_OpenModalPage_PreservesPendingResult()
    {
        var owner = new Page(_host, new FirstViewModel());
        var modal = new Page(_host, new SecondViewModel());
        Stack.Show(owner);
        var result = Stack.ShowDialogAsync(modal, owner);

        var act = () => Stack.Show(modal);

        Assert.Throws<InvalidOperationException>(act);
        Assert.Equal([owner.ViewModel, modal.ViewModel], Stack.History);
        Stack.Clear();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => result);
    }

    [Fact]
    public async Task ShowDialogAsync_ClosedPageOwner_Throws()
    {
        var owner = new Page(_host, new FirstViewModel());
        var modal = new Page(_host, new SecondViewModel());
        Stack.Show(owner);
        await Stack.RequestCloseAsync(owner);

        Action act = () => { _ = Stack.ShowDialogAsync(modal, owner); };

        Assert.Throws<InvalidOperationException>(act);
        Assert.Empty(Stack.History);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ShowDialogAsync_WithTransition_SlidesInAndOut(bool back)
    {
        var surface = new TransitionSurface();
        var owner = new Page(surface, new FirstViewModel());
        var modal = new Page(surface, new SecondViewModel());
        surface.Stack.Show(owner);

        var result = surface.Stack.ShowDialogAsync(modal, owner);
        var opening = (surface.Forward, surface.Stack.Current);
        surface.Release();
        var close = back ? surface.Stack.GoBackAsync() : surface.Stack.RequestCloseAsync(modal);
        var closing = (surface.Forward, surface.Stack.Current, result.IsCompleted);
        surface.Release();

        Assert.Equal((true, owner), opening);
        Assert.Equal((false, modal, false), closing);
        Assert.True(await close);
        await result;
        Assert.Same(owner, surface.Stack.Current);
    }

    [Fact]
    public async Task ShowDialogAsync_OwnerClosesDuringTransition_DoesNotOpenModal()
    {
        var surface = new TransitionSurface();
        var owner = new Page(surface, new FirstViewModel());
        var modal = new Page(surface, new SecondViewModel());
        surface.Stack.Show(owner);
        var result = surface.Stack.ShowDialogAsync(modal, owner);

        await surface.Stack.RequestCloseAsync(owner);
        surface.Release();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => result);
        Assert.Empty(surface.Stack.History);
    }

    [Fact]
    public async Task ShowAsync_OwnerBehindModal_ReportsPageNotCurrent()
    {
        var surface = new ResultSurface();
        var owner = new Page(surface, new FirstViewModel());
        var modal = new Page(surface, new SecondViewModel());
        var replacement = new Page(surface, owner.ViewModel);
        surface.Stack.Show(owner);
        _ = surface.Stack.ShowDialogAsync(modal, owner);

        await surface.Stack.ShowAsync(replacement, null, new ShowOptions(), CancellationToken.None);

        Assert.False(surface.Result);
        Assert.True(surface.Forward);
        Assert.Same(modal, surface.Stack.Current);
    }

    [Fact]
    public async Task GoBackAsync_WithTransition_WaitsForBackwardHandoff()
    {
        var surface = new TransitionSurface();
        var first = new Page(surface, new FirstViewModel());
        var second = new Page(surface, new SecondViewModel());
        surface.Stack.Show(first);
        surface.Stack.Show(second);

        var pending = surface.Stack.GoBackAsync();
        var currentBeforeHandoff = surface.Stack.Current;
        surface.Release();

        Assert.False(surface.Forward);
        Assert.Same(second, currentBeforeHandoff);
        Assert.True(await pending);
        Assert.Same(first, surface.Stack.Current);
    }

    [Fact]
    public async Task GoBackAsync_HostClearsDuringTransition_LeavesHostEmpty()
    {
        var surface = new TransitionSurface();
        surface.Stack.Show(new Page(surface, new FirstViewModel()));
        surface.Stack.Show(new Page(surface, new SecondViewModel()));
        var pending = surface.Stack.GoBackAsync();

        surface.Stack.Clear();
        surface.Release();

        Assert.False(await pending);
        Assert.True(surface.Token.IsCancellationRequested);
        Assert.Empty(surface.Stack.History);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Show_CurrentPageWithReplace_KeepsPage(bool asynchronous)
    {
        var page = new Page(_host, new FirstViewModel());
        Stack.Show(page);
        var options = new ShowOptions { History = NavigationHistoryAction.Replace };

        if (asynchronous)
        {
            await Stack.ShowAsync(page, null, options, CancellationToken.None);
        }
        else
        {
            Stack.Show(page, options);
        }

        Assert.Same(page, Stack.Current);
        Assert.Same(page.ViewModel, Assert.Single(Stack.History));
        Assert.Same(page.Ref, _host.CurrentView);
    }

    [Fact]
    public async Task ShowAsync_LoadCallbackStartsAnotherTransition_RejectsNestedTransition()
    {
        var surface = new ResultSurface();
        var first = new Page(surface, new FirstViewModel());
        var second = new Page(surface, new SecondViewModel());
        Task nested = null;
        first.Loaded += (_, _) => nested = surface.Stack.ShowAsync(second, null, new ShowOptions(), CancellationToken.None);

        await surface.Stack.ShowAsync(first, null, new ShowOptions(), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() => nested);
        Assert.Same(first, surface.Stack.Current);
        Assert.Same(first.ViewModel, Assert.Single(surface.Stack.History));
    }

    [Fact]
    public void Clear_ClosedCallbackShowsPage_LeavesEmptyHost()
    {
        var current = new Page(_host, new FirstViewModel());
        var destination = new Page(_host, new SecondViewModel());
        Exception failure = null;
        Stack.Show(current);
        current.Closed += (_, _) => failure = Record.Exception(() => Stack.Show(destination));

        Stack.Clear();

        Assert.IsAssignableFrom<OperationCanceledException>(failure);
        Assert.Empty(Stack.History);
        Assert.Null(_host.CurrentView);
    }

    [Fact]
    public async Task Clear_OwnerlessTransition_CancelsPendingHandoff()
    {
        var surface = new TransitionSurface();
        var destination = new Page(surface, new FirstViewModel());
        var pending = surface.Stack.ShowAsync(destination, null, new ShowOptions(), CancellationToken.None);

        surface.Stack.Clear();
        surface.Release();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        Assert.True(surface.Token.IsCancellationRequested);
        Assert.Empty(surface.Stack.History);
        Assert.Null(surface.CurrentView);
    }

    [Fact]
    public async Task ShowAsync_ClearDuringBinding_DoesNotReopenHost()
    {
        var existing = new Page(_host, new FirstViewModel());
        var destination = new Page(_host, new SecondViewModel()) { Binding = Stack.Clear };
        Stack.Show(existing);

        var show = () => Stack.ShowAsync(destination, null, new ShowOptions(), CancellationToken.None);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(show);
        Assert.Empty(Stack.History);
        Assert.Null(_host.CurrentView);
    }

    [Fact]
    public async Task ShowAsync_CallerCancelsAfterHandoff_CompletesTransition()
    {
        var surface = new RevealSurface();
        var destination = new Page(surface, new FirstViewModel());
        using var cancellation = new CancellationTokenSource();
        var pending = surface.Stack.ShowAsync(destination, null, new ShowOptions(), cancellation.Token);

        cancellation.Cancel();
        surface.Release();
        await pending;

        Assert.Same(destination, surface.Stack.Current);
        Assert.False(surface.Token.IsCancellationRequested);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Clear_AfterHandoff_CancelsTransition(bool handleCancellation)
    {
        var surface = new RevealSurface(handleCancellation);
        var destination = new Page(surface, new FirstViewModel());
        var pending = surface.Stack.ShowAsync(destination, null, new ShowOptions(), CancellationToken.None);

        surface.Stack.Clear();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        Assert.Empty(surface.Stack.History);
        Assert.True(surface.Token.IsCancellationRequested);
    }

    [Fact]
    public async Task Show_BindingClosesEarlierPage_ReplacesCorrectEntry()
    {
        var first = new Page(_host, new FirstViewModel());
        var second = new Page(_host, new SecondViewModel());
        var third = new Page(_host, new ThirdViewModel());
        Stack.Show(first);
        Stack.Show(second);
        Stack.Show(third);
        var replacement = new Page(_host, second.ViewModel)
        {
            Binding = first.Close
        };

        Stack.Show(replacement);

        Assert.Equal([third.ViewModel, replacement.ViewModel], Stack.History);
        Assert.Same(replacement, Stack.Current);
    }

    [Fact]
    public async Task Activate_BindingClosesTarget_LeavesItClosed()
    {
        var first = new Page(_host, new FirstViewModel());
        var second = new Page(_host, new SecondViewModel());
        Stack.Show(first);
        Stack.Show(second);
        first.Binding = first.Close;

        var activated = Stack.Activate(first.ViewModel);

        Assert.False(activated);
        Assert.Equal([second.ViewModel], Stack.History);
        Assert.Same(second.Ref, _host.CurrentView);
    }

    [Fact]
    public async Task RequestCloseAsync_VetoThenActivate_KeepsModelLoaded()
    {
        var model = new FirstViewModel();
        var page = new Page(_host, model)
        {
            CloseDecision = Task.FromResult(false)
        };
        Stack.Show(page);
        Stack.Show(new Page(_host, new SecondViewModel()));

        Assert.False(await Stack.RequestCloseAsync(page));
        Assert.True(Stack.Activate(model));
        Assert.Equal(1, model.LoadedCount);
        Assert.Equal(0, model.ClosedCount);
    }

    [Fact]
    public async Task Show_LoadedSubscriberReplacesPage_OnlyLoadsModelOnce()
    {
        var model = new FirstViewModel();
        var original = new Page(_host, model);
        var replacement = new Page(_host, model);
        original.Loaded += (_, _) => Stack.Show(replacement);

        Stack.Show(original);

        Assert.Same(replacement, Stack.Current);
        Assert.Equal(1, model.LoadedCount);
    }

    [Fact]
    public async Task GoBackAsync_BindingClosesPreviousPage_RevealsRemainingPage()
    {
        var first = new Page(_host, new FirstViewModel());
        var second = new Page(_host, new SecondViewModel());
        var third = new Page(_host, new ThirdViewModel());
        Stack.Show(first);
        Stack.Show(second);
        Stack.Show(third);
        second.Binding = second.Close;

        var closed = await Stack.GoBackAsync();

        Assert.True(closed);
        Assert.Equal([first.ViewModel], Stack.History);
        Assert.Same(first.Ref, _host.CurrentView);
    }

    [Fact]
    public async Task GoBackAsync_PredecessorClosesDuringConfirmation_KeepsLastPage()
    {
        var approval = new TaskCompletionSource<bool>();
        var first = new Page(_host, new FirstViewModel());
        var second = new Page(_host, new SecondViewModel())
        {
            CloseDecision = approval.Task
        };
        Stack.Show(first);
        Stack.Show(second);

        var back = Stack.GoBackAsync();
        var wasPending = !back.IsCompleted;
        await Stack.RequestCloseAsync(first);
        approval.SetResult(true);

        Assert.True(wasPending);
        Assert.False(await back);
        Assert.False(Stack.CanPop);
        Assert.Same(second.ViewModel, Assert.Single(Stack.History));
    }

    [Fact]
    public async Task GoBackAsync_BindingClosesOnlyPredecessor_KeepsLastPage()
    {
        var first = new Page(_host, new FirstViewModel());
        var second = new Page(_host, new SecondViewModel());
        Stack.Show(first);
        Stack.Show(second);
        first.Binding = first.Close;

        var closed = await Stack.GoBackAsync();

        Assert.False(closed);
        Assert.Same(second.ViewModel, Assert.Single(Stack.History));
        Assert.Same(second.Ref, _host.CurrentView);
    }

    [Fact]
    public async Task GoBackAsync_BindingOpensModal_KeepsItsOwner()
    {
        var first = new Page(_host, new FirstViewModel());
        var second = new Page(_host, new SecondViewModel());
        var modal = new Page(_host, new ThirdViewModel());
        Stack.Show(first);
        Stack.Show(second);
        first.Binding = () => { _ = Stack.ShowDialogAsync(modal, second); };

        var closed = await Stack.GoBackAsync();

        Assert.False(closed);
        Assert.Equal([first.ViewModel, second.ViewModel, modal.ViewModel], Stack.History);
        Assert.Same(second, modal.Owner);
        Assert.Same(modal.Ref, _host.CurrentView);
    }

    [Fact]
    public async Task ShowDialogAsync_BindingClosesOwner_RejectsModal()
    {
        var owner = new Page(_host, new FirstViewModel());
        var modal = new Page(_host, new SecondViewModel())
        {
            Binding = owner.Close
        };
        Stack.Show(owner);

        var present = () => { _ = Stack.ShowDialogAsync(modal, owner); };

        Assert.Throws<InvalidOperationException>(present);
        Assert.Empty(Stack.History);
        Assert.Null(_host.CurrentView);
    }

    [Fact]
    public async Task ShowDialogAsync_BindingReplacesOwner_UsesOpenOwner()
    {
        var owner = new Page(_host, new FirstViewModel());
        var replacement = new Page(_host, owner.ViewModel);
        var modal = new Page(_host, new SecondViewModel());
        Stack.Show(owner);
        modal.Binding = () => { Stack.Show(replacement); };

        var result = Stack.ShowDialogAsync(modal, owner);

        Assert.False(result.IsCompleted);
        Assert.Same(replacement, modal.Owner);
        Assert.Same(modal.Ref, _host.CurrentView);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Show_LoadClosesAnotherPageThenFails_RestoresHistory(bool closeVisiblePage)
    {
        var first = new Page(_host, new FirstViewModel());
        var second = new Page(_host, new SecondViewModel());
        var third = new Page(_host, new ThirdViewModel());
        Stack.Show(first);
        Stack.Show(second);
        Stack.Show(third);
        var replacement = new Page(_host, second.ViewModel);
        var pageToClose = closeVisiblePage ? third : first;
        var earlier = closeVisiblePage ? first : second;
        var visible = closeVisiblePage ? second : third;
        var failure = new InvalidOperationException("Loading the replacement failed.");
        replacement.Loaded += (_, _) =>
        {
            pageToClose.Close();
            throw failure;
        };

        var present = () => { Stack.Show(replacement); };

        Assert.Same(failure, Assert.Throws<InvalidOperationException>(present));
        Assert.Equal([earlier.ViewModel, visible.ViewModel], Stack.History);
        Assert.Same(visible.Ref, _host.CurrentView);
        Assert.True(Stack.CanPop);
    }

    [Fact]
    public async Task Show_LoadOpensModalThenFails_CancelsModal()
    {
        var previous = new Page(_host, new FirstViewModel());
        var owner = new Page(_host, new SecondViewModel());
        var modal = new Page(_host, new ThirdViewModel());
        var failure = new InvalidOperationException("Loading the owner failed.");
        Stack.Show(previous);
        Task modalResult = null;
        owner.Loaded += (_, _) =>
        {
            modalResult = Stack.ShowDialogAsync(modal, owner);
            throw failure;
        };

        var present = () => { Stack.Show(owner); };

        Assert.Same(failure, Assert.Throws<InvalidOperationException>(present));
        Assert.True(modalResult.IsCanceled);
        Assert.Equal([previous.ViewModel], Stack.History);
        Assert.Same(previous.Ref, _host.CurrentView);
    }

    [Fact]
    public async Task RequestCloseAsync_AsyncApproval_RaisesClosed()
    {
        var root = new Page(_host, new FirstViewModel());
        var model = new SecondViewModel
        {
            ClosingCancel = true,
            ClosingAsyncCancel = false
        };
        var child = new Page(_host, model);
        Stack.Show(root);
        var dialog = Stack.ShowDialogAsync(child, root);

        var closed = await Stack.RequestCloseAsync(child);

        Assert.True(closed);
        Assert.True(dialog.IsCompletedSuccessfully);
        Assert.Equal(1, model.ClosingRaised);
        Assert.Equal(1, model.ClosingAsyncRaised);
        Assert.Equal(1, model.ClosedRaised);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GoBackAsync_ModalReturnsPastEditor_HonorsConfirmation(bool approve)
    {
        var root = new Page(_host, new FirstViewModel());
        var editorModel = new SecondViewModel
        {
            ClosingCancel = true,
            ClosingAsyncCancel = !approve
        };
        var editor = new Page(_host, editorModel);
        var modal = new Page(_host, new ThirdViewModel());
        Stack.Show(root);
        Stack.Show(editor);
        var pending = Stack.ShowDialogAsync(modal, root);

        var closed = await Stack.GoBackAsync();

        Assert.Equal(approve, closed);
        Assert.Equal(1, editorModel.ClosingAsyncRaised);
        Assert.Equal(approve ? 1 : 0, editorModel.ClosedRaised);
        Assert.Same(approve ? root : modal, Stack.Current);
        Assert.Equal(approve ? 1 : 3, Stack.History.Count);
        Assert.Equal(approve, pending.IsCompleted);
    }

    private class Surface : INavigationSurface<object>
    {
        public Surface() => Stack = new(this);

        public FakeDialogManager DialogManager { get; } = new(Mock.Of<IDialogFactory>());
        public NavigationStack<Page, object> Stack { get; }
        public object CurrentView { get; set; }
    }

    private class TransitionSurface : Surface, INavigationTransition
    {
        private TaskCompletionSource _release = new();
        public CancellationToken Token { get; private set; }
        public bool Forward { get; private set; }

        public async Task TransitionAsync(Func<bool> commit, bool forward, CancellationToken cancellationToken)
        {
            Token = cancellationToken;
            Forward = forward;
            await _release.Task;
            commit();
        }

        public void Release()
        {
            var release = _release;
            _release = new();
            release.SetResult();
        }
    }

    private class ResultSurface : Surface, INavigationTransition
    {
        public bool Result { get; private set; }
        public bool Forward { get; private set; }

        public Task TransitionAsync(Func<bool> commit, bool forward, CancellationToken cancellationToken)
        {
            Forward = forward;
            Result = commit();
            return Task.CompletedTask;
        }
    }

    private class RevealSurface(bool handleCancellation = false) : Surface, INavigationTransition
    {
        private readonly TaskCompletionSource _release = new();
        public CancellationToken Token { get; private set; }

        public async Task TransitionAsync(Func<bool> commit, bool forward, CancellationToken cancellationToken)
        {
            Token = cancellationToken;
            commit();
            try
            {
                await _release.Task.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (handleCancellation)
            {
            }
        }

        public void Release() => _release.SetResult();
    }

    private class Page : NavigationPage<object>
    {
        private readonly Surface _host;

        public Page(Surface host, INotifyPropertyChanged model)
        {
            _host = host;
            Initialize(model, new(typeof(object), () => new object()));
        }

        public Action Binding { get; set; }
        public Task<bool> CloseDecision { get; set; }
        public override object RefObj => Ref;
        public override bool IsEnabled { get; set; } = true;
        public override bool IsVisible => Ref is { } view && ReferenceEquals(view, _host.CurrentView);

        protected override void Bind(object view, INotifyPropertyChanged model) => Binding?.Invoke();
        protected override Task<bool> ConfirmCloseAsync() => CloseDecision ?? _host.DialogManager.ConfirmViewClosingAsync(this);
        protected override Task CloseAsync() => _host.Stack.RequestCloseAsync(this);

        public override void Show(IView owner) => throw new NotSupportedException();
        public override Task ShowDialogAsync(IView owner) => throw new NotSupportedException();
        public override void Activate() => throw new NotSupportedException();
    }
}
