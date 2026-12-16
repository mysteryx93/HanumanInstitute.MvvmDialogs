using System.Collections.Specialized;
using System.Runtime.ExceptionServices;

namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Tracks navigation order, modal owners and pending close decisions for a single host.
/// </summary>
public class NavigationStack<TPage, TView>
    where TPage : NavigationEntry<TView>
    where TView : class
{
    /// <summary>
    /// Gets the first page in the navigation history.
    /// </summary>
    public TPage? First => _stack.FirstOrDefault();

    /// <summary>
    /// Occurs after entries are added, removed or reordered.
    /// </summary>
    public event EventHandler? HistoryChanged;
    // Set while a page change awaits its transition.
    private bool _presenting;
    // Completes when the running page change finishes. Requests made meanwhile wait for it.
    private Task _transition = Task.CompletedTask;
    private bool _handingOff;
    private CancellationTokenSource _clearLifetime = new();

    private readonly List<TPage> _stack = [];
    private readonly INavigationSurface<TView> _host;

    /// <summary>
    /// Gets or sets the transition for the attached presentation surface.
    /// </summary>
    public INavigationTransition? Transition { get; set; }

    internal Func<object?>? GetFallbackTransition { get; set; }

    /// <summary>
    /// Gets or sets the logger that receives navigation events, such as the host's DialogManager.Logger.
    /// </summary>
    public ILogger? Logger { get; set; }

    /// <summary>
    /// Attaches an empty history to its presentation surface.
    /// </summary>
    /// <param name="host">The surface that presents navigation entries.</param>
    public NavigationStack(INavigationSurface<TView> host)
    {
        _host = host.CheckNotNull();
        Transition = host as INavigationTransition;
        _history = new ViewModelHistory(_stack);
    }

    /// <summary>
    /// Gets the models in navigation order as a live, read-only list.
    /// It raises CollectionChanged when the history changes, so a list control can bind to it.
    /// </summary>
    public IReadOnlyList<INotifyPropertyChanged> History => _history;
    private readonly ViewModelHistory _history;

    /// <summary>
    /// Gets the last open entry.
    /// </summary>
    public TPage? Current => _stack.LastOrDefault();

    /// <summary>
    /// Gets whether Back can close the visible page and reveal a previous entry.
    /// </summary>
    public bool CanPop => _stack.Count > 1 && Current!.Ref is { } view && ReferenceEquals(_host.CurrentView, view);

    /// <summary>
    /// Gets whether a Back button should be enabled: a previous page exists and no page change is animating.
    /// Back requested during an animation is ignored, so hardware Back should still be claimed when CanPop is true.
    /// </summary>
    public bool CanGoBack => CanPop && !IsTransitioning;

    /// <summary>
    /// Gets whether a page change is animating.
    /// </summary>
    public bool IsTransitioning => _presenting && Transition != null;

    /// <summary>
    /// Occurs when a page change starts or finishes animating.
    /// </summary>
    public event EventHandler? TransitionChanged;

    /// <summary>
    /// Requests closure of the current page while preserving the last remaining entry.
    /// </summary>
    public Task<bool> GoBackAsync()
    {
        if (CanPop)
        {
            return RequestCloseAsync(Current!, back: true);
        }
        Logger?.BackUnavailable(_stack.Count);
        return Task.FromResult(false);
    }

    /// <summary>
    /// Confirms closure of every page above the target, then reveals it with one reverse transition.
    /// A modal page whose owner stays open completes its result. Pages it owns are canceled.
    /// </summary>
    /// <param name="target">The view model to return to.</param>
    /// <returns>True when pages closed and the target is current.</returns>
    public Task<bool> GoBackAsync(INotifyPropertyChanged target)
    {
        var page = FindOpenView(target);
        if (page == null || ReferenceEquals(page, Current) || IsTransitioning)
        {
            return Task.FromResult(false);
        }
        var removed = PagesAbove(page);
        return removed.Any(x => x.IsConfirming || x.PendingClose is { IsCompleted: false })
            ? Task.FromResult(false)
            : GoBackToAsync(page, removed);
    }

    // Newest first, like a close request.
    private TPage[] PagesAbove(TPage page) => _stack.Skip(_stack.IndexOf(page) + 1).Reverse().ToArray();

    // An earlier confirmation may have closed the host or another page in this request.
    private async Task<bool> ConfirmPagesAsync(TPage target, TPage[] removed)
    {
        try
        {
            foreach (var entry in removed)
            {
                if (!IsOpen(target) || !IsOpen(entry))
                {
                    return false;
                }
                if (!await entry.ConfirmAsync())
                {
                    Logger?.CloseDeclined(entry.ViewModel.GetType());
                    return false;
                }
            }
        }
        catch (OperationCanceledException) when (!IsOpen(target))
        {
            return false;
        }
        return true;
    }

    private async Task<bool> GoBackToAsync(TPage target, TPage[] removed)
    {
        if (!await ConfirmPagesAsync(target, removed) || !Unchanged() || IsTransitioning)
        {
            return false;
        }
        return await PresentCloseAsync(removed, Commit);

        // Confirmation callbacks can change the history. The approved pages must still be the ones above the target.
        bool Unchanged() => IsOpen(target) && removed.SequenceEqual(PagesAbove(target));

        bool Commit() => RemovePages(removed, null, completeOwned: true, stillValid: Unchanged) && ReferenceEquals(Current, target);
    }

    // Reads the transition from a live view, or keeps the one read before its view was released.
    private static object? DeclaredTransition(TPage? page)
    {
        if (page?.Ref is { } view)
        {
            page.ReadDeclarations(view);
        }
        return page?.Transition;
    }

    /// <summary>
    /// Cancels a presentation that failed before the host could complete it.
    /// </summary>
    /// <param name="page">The page to retire.</param>
    public void Abandon(TPage page) => RemovePages(PagesToClose(page, returnToOwner: false), completed: null);

    /// <summary>
    /// Retires every entry and cancels pending modal results when the host closes.
    /// </summary>
    public void Clear()
    {
        if (_clearLifetime.IsCancellationRequested)
        {
            return;
        }

        using var lifetime = _clearLifetime;
        try
        {
            try
            {
                lifetime.Cancel();
            }
            finally
            {
                if (_stack.Count > 0)
                {
                    Logger?.HistoryCleared(_stack.Count);
                }
                RemovePages(_stack.ToArray(), completed: null);
            }
        }
        finally
        {
            _clearLifetime = new();
        }
    }

    /// <summary>
    /// Confirms closure of the open pages before the host window closes.
    /// </summary>
    /// <returns>True if the same set of pages approved closure.</returns>
    public async Task<bool> ConfirmCloseAllAsync()
    {
        var pages = _stack.ToArray();
        for (var i = pages.Length - 1; i >= 0; i--)
        {
            var page = pages[i];
            try
            {
                if (page.IsConfirming || page.PendingClose is { IsCompleted: false } ||
                    !await page.ConfirmAsync() || !pages.SequenceEqual(_stack))
                {
                    return false;
                }
            }
            catch (OperationCanceledException) when (!pages.SequenceEqual(_stack))
            {
                return false;
            }
        }
        return true;
    }

    // A read-only view of the stack's models. List controls need IList and INotifyCollectionChanged to follow it.
    private class ViewModelHistory(List<TPage> stack) : IReadOnlyList<INotifyPropertyChanged>, IList, INotifyCollectionChanged
    {
        private static readonly NotifyCollectionChangedEventArgs s_reset = new(NotifyCollectionChangedAction.Reset);

        public event NotifyCollectionChangedEventHandler? CollectionChanged;

        // Lists may hold changes from several stack operations, so a reset is the only accurate notification.
        public void RaiseReset() => CollectionChanged?.Invoke(this, s_reset);

        public int Count => stack.Count;
        public INotifyPropertyChanged this[int index] => stack[index].ViewModel;
        public IEnumerator<INotifyPropertyChanged> GetEnumerator() => stack.Select(x => x.ViewModel).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public bool IsReadOnly => true;
        public bool IsFixedSize => false;
        public bool IsSynchronized => false;
        public object SyncRoot => this;
        object? IList.this[int index]
        {
            get => this[index];
            set => throw ReadOnly();
        }
        public bool Contains(object? value) => IndexOf(value) >= 0;
        public int IndexOf(object? value) => stack.FindIndex(x => ReferenceEquals(x.ViewModel, value));
        public void CopyTo(Array array, int index)
        {
            foreach (var model in this)
            {
                array.SetValue(model, index++);
            }
        }
        public int Add(object? value) => throw ReadOnly();
        public void Insert(int index, object? value) => throw ReadOnly();
        public void Remove(object? value) => throw ReadOnly();
        public void RemoveAt(int index) => throw ReadOnly();
        public void Clear() => throw ReadOnly();

        private static NotSupportedException ReadOnly() => new("Navigation history is read-only.");
    }

    /// <summary>
    /// Finds the open entry for the specified model instance.
    /// </summary>
    /// <param name="model">The view model to find.</param>
    public TPage? FindOpenView(INotifyPropertyChanged model) =>
        _stack.FindLast(x => ReferenceEquals(x.ViewModel, model));

    /// <summary>
    /// Checks whether a particular entry belongs to this host.
    /// </summary>
    /// <param name="page">The navigation entry to use.</param>
    public bool IsOpen(TPage page) => _stack.Contains(page);

    private bool OwnsModal(TPage page) => _stack.Any(x => ReferenceEquals(x.Owner, page));

    /// <summary>
    /// Shows a page as a modal of its owner, using the host transition when available, and waits for its result.
    /// A request made during another page change opens once that change finishes.
    /// </summary>
    /// <param name="page">The navigation entry to use.</param>
    /// <param name="owner">The owner of the dialog.</param>
    /// <exception cref="InvalidOperationException">The view model is already open or the stack owner is closed.</exception>
    /// <exception cref="OperationCanceledException">The owner or the host closed before the dialog.</exception>
    public Task ShowDialogAsync(TPage page, IView owner)
    {
        if (Transition != null && page.UsesNavigationTransition)
        {
            return ShowModalAsync(page, owner);
        }
        return _presenting && !_handingOff ? ShowAfterTransitionAsync(page, owner) : ShowCore(page, owner);
    }

    // Opens a modal that skips the page transition once the running page change finishes.
    private async Task ShowAfterTransitionAsync(TPage page, IView owner)
    {
        using (var lifetime = new DialogLifetime(owner, _clearLifetime.Token))
        {
            await WaitForTransitionAsync(lifetime.Token);
        }
        await ShowCore(page, owner);
    }

    // Waits for the modal result and the transitions that open and close the page.
    private async Task ShowModalAsync(TPage page, IView owner)
    {
        Task? result = null;
        try
        {
            // Lifecycle callbacks can open a modal while the current transition hands off.
            if (_handingOff)
            {
                result = ShowCore(page, owner);
            }
            else
            {
                await PresentForwardAsync(page, owner, CommitModal, CancellationToken.None);
            }
        }
        catch (Exception error) when (result != null && IsOpen(page))
        {
            try
            {
                Abandon(page);
            }
            catch (Exception cleanupError)
            {
                throw new AggregateException(error, cleanupError);
            }
            throw;
        }

        await result!;
        if (page.PendingClose is { } close)
        {
            await close;
        }

        bool CommitModal()
        {
            result = ShowCore(page, owner);
            return ReferenceEquals(Current, page);
        }
    }

    /// <summary>
    /// Shows a modeless page above the current one, without a transition.
    /// Hosts use it for their first page and for pages they present themselves.
    /// </summary>
    /// <param name="page">The navigation entry to use.</param>
    /// <param name="history">How the page changes Back history.</param>
    /// <exception cref="InvalidOperationException">The page is already open as a modal or another page change is awaiting its transition.</exception>
    /// <exception cref="NotSupportedException">The history action is NewWindow, which a single history can't apply.</exception>
    public void Show(TPage page, NavigationAction history = NavigationAction.Push)
    {
        ThrowIfNewWindow(history);
        if (!_handingOff)
        {
            ThrowIfPresenting();
        }
        Commit(page, history, null);
    }

    /// <summary>
    /// Shows a modeless page above the current one at the handoff of the host's transition.
    /// A request made during another page change starts once that change finishes.
    /// A request made by a callback during the handoff opens at once, within the running transition.
    /// Closing the source before the handoff cancels the request.
    /// </summary>
    /// <param name="page">The navigation entry to use.</param>
    /// <param name="source">The view that requested the page, or null. Replace removes this page from history, or the current page when the source is not in history.</param>
    /// <param name="history">How the page changes Back history.</param>
    /// <param name="token">Cancels the request before the handoff.</param>
    /// <exception cref="InvalidOperationException">The page is already open as a modal.</exception>
    /// <exception cref="OperationCanceledException">The request was canceled or its source closed before handoff, or the host closed during the transition.</exception>
    /// <exception cref="NotSupportedException">The history action is NewWindow, which a single history can't apply.</exception>
    public Task ShowAsync(TPage page, IView? source, NavigationAction history, CancellationToken token)
    {
        ThrowIfNewWindow(history);
        return PresentForwardAsync(page, source, () => Commit(page, history, source), token);
    }

    // A host that opens windows handles NewWindow before its stack; reaching a stack means the host has one window.
    private static void ThrowIfNewWindow(NavigationAction history)
    {
        if (history == NavigationAction.NewWindow)
        {
            throw new NotSupportedException("This host can't open another window.");
        }
    }

    /// <summary>
    /// Waits until no page change is awaiting its transition.
    /// A host that presents an entry outside the stack's requests can wait before showing it.
    /// </summary>
    /// <param name="token">Cancels the wait.</param>
    /// <returns>A task that completes when no page change is running.</returns>
    /// <exception cref="OperationCanceledException">The wait was canceled.</exception>
    public async Task WaitForTransitionAsync(CancellationToken token)
    {
        // Another waiter can start the next page change first, so check again on each resume.
        while (_presenting)
        {
            token.ThrowIfCancellationRequested();
            // Resume after cancellation callbacks return, such as those of Clear.
            var canceled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            using (token.Register(() => canceled.TrySetCanceled(token)))
            {
                await await Task.WhenAny(_transition, canceled.Task);
            }
        }
        token.ThrowIfCancellationRequested();
    }

    // The source can cancel the opening until the host hands off to the new page.
    private async Task PresentForwardAsync(TPage page, IView? source, Func<bool> commit, CancellationToken token)
    {
        // A lifecycle callback during the handoff, such as a redirect, joins the running transition.
        if (_handingOff)
        {
            token.ThrowIfCancellationRequested();
            commit();
            await _transition;
            return;
        }
        using var lifetime = source == null ? null : new DialogLifetime(source, token);
        using var presentation = CancellationTokenSource.CreateLinkedTokenSource(_clearLifetime.Token);
        using var request = (lifetime?.Token ?? token).Register(presentation.Cancel);
        try
        {
            if (_presenting)
            {
                Logger?.PageWaiting(page.ViewModel.GetType());
            }
            await WaitForTransitionAsync(presentation.Token);
            // The opening page declares the transition once its view exists.
            await PresentAsync(CommitShow, forward: true, () => DeclaredTransition(Current), presentation.Token);
        }
        catch (OperationCanceledException)
        {
            Logger?.PageShowCanceled(page.ViewModel.GetType());
            throw;
        }

        bool CommitShow()
        {
            request.Dispose();
            presentation.Token.ThrowIfCancellationRequested();
            lifetime?.StopObservingOwner();
            return commit();
        }
    }

    // Awaits the host's animation and allows exactly one handoff.
    private async Task<bool> PresentAsync(Func<bool> commit, bool forward, Func<object?> pageTransition, CancellationToken token)
    {
        var accepting = true;
        var committed = false;
        // Queued requests resume after this change's caller continues.
        var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _transition = done.Task;
        _presenting = true;
        var animated = Transition != null;
        try
        {
            if (animated)
            {
                TransitionChanged?.Invoke(this, EventArgs.Empty);
            }
            token.ThrowIfCancellationRequested();
            if (Transition is not { } transition)
            {
                return Handoff();
            }
            var getFallbackTransition = GetFallbackTransition;
            var context = new NavigationTransitionContext(Handoff, forward, () => pageTransition() ?? getFallbackTransition?.Invoke());
            await transition.TransitionAsync(context, token);
            token.ThrowIfCancellationRequested();
            if (accepting)
            {
                throw new InvalidOperationException("The transition completed without presenting the page.");
            }
            return committed;
        }
        finally
        {
            accepting = false;
            _presenting = false;
            done.TrySetResult(true);
            if (animated)
            {
                TransitionChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        // The transition calls the handoff once and reveals the page only if it opened.
        // Callbacks may show pages synchronously without starting a second transition.
        bool Handoff()
        {
            if (!accepting)
            {
                return false;
            }
            accepting = false;
            token.ThrowIfCancellationRequested();
            _handingOff = true;
            try
            {
                return committed = commit();
            }
            finally
            {
                _handingOff = false;
            }
        }
    }

    // Synchronous Show cannot wait for the running page change.
    private void ThrowIfPresenting()
    {
        if (_presenting)
        {
            throw new InvalidOperationException("Another page change is in progress.");
        }
    }

    // Presents the destination before applying its history policy.
    // Replace retires the page that made the request; a queued request may find another page current by then.
    private bool Commit(TPage page, NavigationAction history, IView? source)
    {
        var outgoing = source is TPage requester && IsOpen(requester) ? requester : Current;
        var reset = history == NavigationAction.Reset;
        try
        {
            ShowCore(page, null, reset);
        }
        catch
        {
            if (!IsOpen(page))
            {
                page.ReleaseStrongReference();
            }
            throw;
        }
        // Supported: a model can close itself while loading, such as when its data fails to load
        // or the user signed out meanwhile. The source page stays, even under Replace.
        if (!IsOpen(page))
        {
            Logger?.PageClosedWhileLoading(page.ViewModel.GetType());
            return false;
        }
        if (reset && ReferenceEquals(Current, page) && _stack.Count > 1)
        {
            RemovePages(_stack.Take(_stack.Count - 1).Reverse().ToArray(), completed: null);
        }
        else if (history == NavigationAction.Replace && outgoing != null && !ReferenceEquals(outgoing, page) && IsOpen(outgoing) &&
            outgoing.Completion == null && !OwnsModal(outgoing))
        {
            RemovePages([outgoing], outgoing);
        }
        if (!ReferenceEquals(Current, page))
        {
            return false;
        }
        Logger?.PageShown(page.ViewModel.GetType(), history, _stack.Count);
        return true;
    }

    private void OnHistoryChanged()
    {
        _history.RaiseReset();
        HistoryChanged?.Invoke(this, EventArgs.Empty);
    }

    // Applies each inactive view's cache mode and releases the views that declare no caching.
    private void ReleaseInactiveViews()
    {
        foreach (var page in _stack.ToArray())
        {
            if (page.Ref is { } view && !ReferenceEquals(_host.CurrentView, view))
            {
                page.ReadDeclarations(view);
                if (page.ViewCacheMode == NavigationViewCacheMode.NoCache)
                {
                    page.ReleaseView();
                }
            }
        }
    }

    // Shows a page above the current one, or a modal of its owner. Showing an open model moves its entry forward.
    private Task ShowCore(TPage page, IView? owner, bool reset = false)
    {
        var hostLifetime = _clearLifetime.Token;
        hostLifetime.ThrowIfCancellationRequested();
        var managedOwner = owner as TPage;
        if (managedOwner == null || !IsOpen(managedOwner))
        {
            managedOwner = owner?.ViewModel is { } model ? FindOpenView(model) : null;
            if (owner is TPage && managedOwner == null)
            {
                throw new InvalidOperationException("The dialog owner is not open.");
            }
            owner = managedOwner ?? owner;
        }
        var previous = FindReplaceablePage();
        // Keep compatible live content when replacing an entry, even if it stays behind a modal.
        if (page.Ref == null && previous?.Ref is { } reusable && reusable.GetType() == page.ViewDef.ViewType)
        {
            page.Ref = reusable;
        }
        // A covered page can be replaced without creating its view. Otherwise binding can change history.
        var view = !reset && previous != null && OwnsModal(previous) ? null : page.Realize();
        hostLifetime.ThrowIfCancellationRequested();
        // An open page that its binding closed stays closed rather than opening again as a new entry.
        if (ReferenceEquals(previous, page) && !IsOpen(page))
        {
            return Task.CompletedTask;
        }
        if (view != null && ReferenceEquals(previous, page))
        {
            page.PrepareToReveal(view);
            hostLifetime.ThrowIfCancellationRequested();
            if (!IsOpen(page))
            {
                return Task.CompletedTask;
            }
        }
        if (managedOwner != null && !IsOpen(managedOwner))
        {
            owner = FindOpenView(managedOwner.ViewModel) ??
                    throw new InvalidOperationException("The dialog owner is not open.");
        }
        previous = FindReplaceablePage();
        var ownsModal = previous != null && OwnsModal(previous);
        if (previous != null && previous != page)
        {
            page.ContinueOpeningFrom(previous);
            if (ownsModal)
            {
                ReparentChildren(previous, page);
            }
        }
        if (previous != null && !reset && ownsModal)
        {
            _stack[_stack.IndexOf(previous)] = page;
            if (previous != page)
            {
                previous.NotifyClosed(notifyModel: false);
            }
            ReleaseInactiveViews();
            OnHistoryChanged();
            return Task.CompletedTask;
        }

        page.Owner = owner;
        var completion = owner == null ? null : new TaskCompletionSource<bool>();
        page.Completion = completion;
        Present(page, view, previous);
        if (owner != null)
        {
            Logger?.ModalPageOpened(page.ViewModel.GetType(), owner.ViewModel?.GetType());
        }
        return completion?.Task ?? Task.CompletedTask;

        // Recheck the page by model after binding because the original entry may have changed.
        TPage? FindReplaceablePage()
        {
            if (IsOpen(page))
            {
                if (owner != null || page.Completion != null)
                {
                    throw new InvalidOperationException("The page is already open and would change or duplicate a modal opening.");
                }
                return page;
            }
            if (ReferenceEquals(page, owner))
            {
                throw new InvalidOperationException("A dialog cannot own itself.");
            }
            var existing = FindOpenView(page.ViewModel);
            if (owner != null && existing != null)
            {
                throw new InvalidOperationException("The view model is already open.");
            }
            return existing?.Completion != null ? null : existing;
        }
    }

    // Moves the page to the front and restores the previous presentation if a callback fails.
    private void Present(TPage page, TView? view, TPage? previous)
    {
        var previousView = _host.CurrentView;
        var previousViewPage = previous != null && previousView != null
            ? _stack.FindLast(x => ReferenceEquals(x.Ref, previousView))
            : null;
        // A load callback can remove earlier entries before we need their relative order.
        var previousIndex = previous == null ? -1 : _stack.IndexOf(previous);
        var predecessors = previous == null ? null : new HashSet<TPage>(_stack.Take(previousIndex));
        if (previous != null)
        {
            _stack.RemoveAt(previousIndex);
        }
        _stack.Add(page);
        try
        {
            // The page is open now, so its view can bind through the dialog service. A binding can close or cover it.
            if (view != null)
            {
                page.PrepareToReveal(view);
            }
            if (IsOpen(page) && ReferenceEquals(Current, page))
            {
                _host.CurrentView = view;
                if (IsOpen(page))
                {
                    page.NotifyLoaded();
                }
            }
        }
        catch
        {
            if (previous != null && _stack.Remove(page))
            {
                var restoreIndex = _stack.TakeWhile(predecessors!.Contains).Count();
                _stack.Insert(restoreIndex, previous);
                ReparentChildren(page, previous);
                RestoreView();
                if (page != previous)
                {
                    page.NotifyClosed(notifyModel: false);
                }
            }
            else if (IsOpen(page))
            {
                Abandon(page);
            }
            throw;
        }
        finally
        {
            if (previous != null && previous != page && !IsOpen(previous))
            {
                previous.NotifyClosed(notifyModel: false);
            }
        }
        ReleaseInactiveViews();
        OnHistoryChanged();

        // Restore the host only if it is still displaying the failed view.
        void RestoreView()
        {
            var restoredView = previousView;
            if (previousViewPage != null && !IsOpen(previousViewPage))
            {
                // An application callback can change the stack again while recreating a view.
                TPage? survivor;
                do
                {
                    if (!ReferenceEquals(_host.CurrentView, view))
                    {
                        return;
                    }
                    survivor = Current;
                    restoredView = survivor?.Ref ?? survivor?.Realize();
                } while (!ReferenceEquals(survivor, Current));
            }
            if (ReferenceEquals(_host.CurrentView, view))
            {
                _host.CurrentView = restoredView;
            }
        }
    }

    // Preserves modal ownership when a page entry is replaced.
    private void ReparentChildren(TPage from, TPage to)
    {
        foreach (var child in _stack.Where(x => ReferenceEquals(x.Owner, from)))
        {
            child.Owner = to;
        }
    }

    /// <summary>
    /// Brings an open page forward as a Show does: it moves to the top of the history with its opening animation,
    /// and the history action applies. The page stays in the same opening, so it is not loaded again.
    /// A request during another page change starts once that change finishes. A page that owns a modal stays in place.
    /// </summary>
    /// <param name="viewModel">The view model of the page.</param>
    /// <param name="history">How the page changes Back history. A modal page moves forward without changing other pages.</param>
    /// <returns>True when the page is current or will come forward once the running change finishes.</returns>
    /// <exception cref="NotSupportedException">The history action is NewWindow, which a single history can't apply.</exception>
    public bool Activate(INotifyPropertyChanged viewModel, NavigationAction history = NavigationAction.Push)
    {
        ThrowIfNewWindow(history);
        var page = FindOpenView(viewModel);
        if (page == null || OwnsModal(page))
        {
            return false;
        }
        if (ReferenceEquals(page, Current) && page.IsVisible)
        {
            return true;
        }
        // Without a running change, the view is built before the animation, so construction and binding failures reach the caller.
        if (!_presenting && !TryRealize(page, out _))
        {
            return false;
        }
        // Activation expires with the target. Replace still removes the outgoing page at handoff.
        var presentation = page.Completion == null
            ? PresentForwardAsync(page, page, CommitActivation, CancellationToken.None)
            : ActivateModalAsync(page);
        if (!presentation.IsCompleted)
        {
            ObserveActivation(presentation, page);
            return true;
        }
        // A failure without a transition reaches the caller, as with Show. A binding can close the page instead.
        presentation.GetAwaiter().GetResult();
        return ReferenceEquals(Current, page);

        bool CommitActivation() => IsOpen(page) && !OwnsModal(page) && Commit(page, history, null);
    }

    // Moves an open modal page forward once no other page change is running.
    private async Task ActivateModalAsync(TPage page)
    {
        var token = _clearLifetime.Token;
        if (_presenting && !_handingOff)
        {
            Logger?.PageWaiting(page.ViewModel.GetType());
            await WaitForTransitionAsync(token);
        }
        if (!IsOpen(page) || OwnsModal(page) || (ReferenceEquals(page, Current) && page.IsVisible) || !TryRealize(page, out var view))
        {
            return;
        }
        if (_handingOff || Transition == null || !page.UsesNavigationTransition)
        {
            Present(page, view, page);
            return;
        }
        await PresentAsync(CommitActivation, forward: true, () => DeclaredTransition(page), token);

        bool CommitActivation()
        {
            if (!IsOpen(page) || OwnsModal(page))
            {
                return false;
            }
            Present(page, view, page);
            return true;
        }
    }

    private async void ObserveActivation(Task presentation, TPage page)
    {
        try
        {
            await presentation.ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception error) when (Logger.LogHandlerFailure(error, $"Activating {page.ViewModel.GetType().Name}"))
        {
        }
    }

    // Builds the page's view for activation. Callbacks during the build may close the page or open a modal above it.
    private bool TryRealize(TPage page, out TView? view)
    {
        view = page.Realize();
        if (!IsOpen(page) || OwnsModal(page))
        {
            return false;
        }
        page.PrepareToReveal(view);
        return IsOpen(page) && !OwnsModal(page);
    }

    // Closing a foreground modal returns to its owner. Removing an owner also retires its modal children.
    private TPage[] PagesToClose(TPage page, bool returnToOwner = true)
    {
        if (page.Completion == null && !OwnsModal(page))
        {
            return [page];
        }

        var removed = new HashSet<TPage>
        {
            page
        };
        // A close confirmation only removes the prompt and its own children.
        if (returnToOwner && ReferenceEquals(page, Current) &&
            page.Owner is TPage owner && !owner.IsConfirming && _stack.Contains(owner))
        {
            removed.UnionWith(_stack.Skip(_stack.IndexOf(owner) + 1));
        }
        foreach (var entry in _stack)
        {
            for (var parent = entry.Owner; parent is TPage ancestor; parent = ancestor.Owner)
            {
                if (removed.Contains(ancestor))
                {
                    removed.Add(entry);
                    break;
                }
            }
        }
        return _stack.Where(removed.Contains).Reverse().ToArray();
    }

    /// <summary>
    /// Confirms closure, then retires the page and its modal descendants.
    /// </summary>
    /// <param name="request">The close request to process.</param>
    /// <param name="back">Whether the request is a Back navigation.</param>
    public Task<bool> RequestCloseAsync(TPage request, bool back = false)
    {
        var page = IsOpen(request) ? request : FindOpenView(request.ViewModel);
        var view = request.Ref;
        if (page == null || (request != page && (view == null || !ReferenceEquals(view, page.Ref))))
        {
            return Task.FromResult(false);
        }
        var pending = page.PendingClose;
        if (pending != null && !pending.IsCompleted)
        {
            return pending;
        }
        if (back && IsTransitioning)
        {
            Logger?.BackIgnored();
            return Task.FromResult(false);
        }
        // Publish the result before confirmation callbacks can request Back again.
        var close = new TaskCompletionSource<Task<bool>>();
        pending = page.PendingClose = close.Task.Unwrap();
        close.SetResult(CloseConfirmedAsync());
        return pending;

        async Task<bool> CloseConfirmedAsync()
        {
            var removed = PagesToClose(page);
            if (!await ConfirmPagesAsync(page, removed))
            {
                return false;
            }
            if (back && IsTransitioning)
            {
                Logger?.BackIgnored();
                return false;
            }
            return await PresentCloseAsync(removed, CommitClose);

            bool CommitClose()
            {
                if (!RemovePages(removed, page, back))
                {
                    return false;
                }
                if (request != page)
                {
                    request.NotifyClosed(notifyModel: false);
                }
                return true;
            }
        }
    }

    // A visible close reverses the animation that opened the oldest page being removed.
    private async Task<bool> PresentCloseAsync(TPage[] removed, Func<bool> close)
    {
        if (Current is { UsesNavigationTransition: true } current && removed.Contains(current) && !_presenting &&
            Transition != null && _stack.Count > removed.Length && CanPop)
        {
            var transition = DeclaredTransition(removed[removed.Length - 1]);
            var token = _clearLifetime.Token;
            try
            {
                return await PresentAsync(close, forward: false, () => transition, token);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return false;
            }
        }
        return close();
    }

    // Commits a close only while its confirmed set of pages is still valid.
    // With completeOwned, a removed modal whose owner stays open completes its result.
    private bool RemovePages(
        TPage[] removed, TPage? completed, bool back = false, bool completeOwned = false, Func<bool>? stillValid = null)
    {
        if (!CanRemove())
        {
            return false;
        }

        TView? next;
        TPage? revealed = null;
        if (removed.Length == _stack.Count)
        {
            _stack.Clear();
            next = null;
        }
        else
        {
            next = _host.CurrentView;
            if (removed.Any(x => x.IsVisible || (x.Ref != null && ReferenceEquals(x.Ref, next))))
            {
                // Binding can close or replace the page we were about to reveal.
                do
                {
                    revealed = FindSurvivor();
                    next = revealed?.Realize();
                    if (!CanRemove())
                    {
                        return false;
                    }
                    if (revealed != null && next != null && ReferenceEquals(revealed, FindSurvivor()))
                    {
                        revealed.PrepareToReveal(next);
                        if (!CanRemove())
                        {
                            return false;
                        }
                    }
                } while (!ReferenceEquals(revealed, FindSurvivor()));
            }
            removed = removed.Where(_stack.Remove).ToArray();
            if (removed.Length == 0)
            {
                return false;
            }
        }
        Exception? failure = null;
        try
        {
            _host.CurrentView = next;
            if (revealed != null && IsOpen(revealed) && revealed.IsVisible)
            {
                revealed.NotifyModelLoaded();
            }
        }
        catch (Exception error)
        {
            failure = error;
        }
        foreach (var entry in removed)
        {
            var completion = entry.Completion;
            var owner = entry.Owner;
            entry.Completion = null;
            entry.Owner = null;
            try
            {
                entry.NotifyClosed();
            }
            catch (Exception error)
            {
                completion?.TrySetException(error);
                failure ??= error;
            }
            finally
            {
                if (entry == completed || (completeOwned && !(owner is TPage ownerPage && removed.Contains(ownerPage))))
                {
                    completion?.TrySetResult(true);
                }
                else if (completion?.TrySetCanceled() == true)
                {
                    Logger?.ModalResultCanceled(entry.ViewModel.GetType());
                }
            }
        }
        OnHistoryChanged();
        Logger?.PagesClosed(string.Join(", ", removed.Select(x => x.ViewModel.GetType().Name)), Current?.ViewModel.GetType());
        if (failure != null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
        return true;

        // Binding can change the approved pages or leave Back without a page to return to.
        bool CanRemove() =>
            (stillValid?.Invoke() ?? true) &&
            (completed == null || (IsOpen(completed) &&
                                   (!back || (_stack.Count > removed.Length && ReferenceEquals(Current, completed))) &&
                                   removed.SequenceEqual(PagesToClose(completed))));

        // A survivor is the last page outside the group already approved for closure.
        TPage? FindSurvivor() => _stack.FindLast(x => !removed.Contains(x));
    }
}
