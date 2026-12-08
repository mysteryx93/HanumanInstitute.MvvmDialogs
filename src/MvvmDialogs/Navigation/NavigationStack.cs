using System.Runtime.ExceptionServices;

namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Tracks navigation order, modal owners and pending close decisions for a single host.
/// </summary>
public class NavigationStack<TPage, TView>
    where TPage : NavigationPage<TView>
    where TView : class
{
    /// <summary>
    /// Gets the first page in the navigation history.
    /// </summary>
    public TPage? First => _stack.FirstOrDefault();

    /// <summary>
    /// Gets or sets the defaults used when showing a page without explicit options.
    /// Unset options keep pages in history and use weak view caching.
    /// </summary>
    public ShowOptions Defaults { get; set; } = new();
    // Set while a page change awaits its transition.
    private bool _presenting;
    private bool _handingOff;
    private CancellationTokenSource _clearLifetime = new();

    private readonly List<TPage> _stack = [];
    private readonly INavigationSurface<TView> _host;

    /// <summary>
    /// Gets or sets the transition for the attached presentation surface.
    /// </summary>
    public INavigationTransition? Transition { get; set; }

    /// <summary>
    /// Attaches an empty history to its presentation surface.
    /// </summary>
    /// <param name="host">The surface that presents navigation entries.</param>
    public NavigationStack(INavigationSurface<TView> host)
    {
        _host = host.CheckNotNull();
        Transition = host as INavigationTransition;
        History = new ViewModelHistory(_stack);
    }

    /// <summary>
    /// Gets the models in navigation order as a live, read-only list.
    /// </summary>
    public IReadOnlyList<INotifyPropertyChanged> History { get; }

    /// <summary>
    /// Gets the last open entry.
    /// </summary>
    public TPage? Current => _stack.LastOrDefault();

    /// <summary>
    /// Gets whether Back can close the visible page and reveal a previous entry.
    /// </summary>
    public bool CanPop => _stack.Count > 1 && Current!.Ref is { } view && ReferenceEquals(_host.CurrentView, view);

    /// <summary>
    /// Requests closure of the current page while preserving the last remaining entry.
    /// </summary>
    public Task<bool> GoBackAsync() => CanPop ? RequestCloseAsync(Current!, back: true) : Task.FromResult(false);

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

    private sealed class ViewModelHistory(List<TPage> stack) : IReadOnlyList<INotifyPropertyChanged>
    {
        public int Count => stack.Count;
        public INotifyPropertyChanged this[int index] => stack[index].ViewModel;
        public IEnumerator<INotifyPropertyChanged> GetEnumerator() => stack.Select(x => x.ViewModel).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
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
    /// </summary>
    /// <param name="page">The navigation entry to use.</param>
    /// <param name="owner">The owner of the dialog.</param>
    /// <exception cref="InvalidOperationException">The page is already open, its stack owner is closed, or another page is transitioning.</exception>
    /// <exception cref="OperationCanceledException">The owner or the host closed before the dialog.</exception>
    public Task ShowDialogAsync(TPage page, IView owner) =>
        Transition == null ? ShowCore(page, owner) : ShowModalAsync(page, owner);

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
                await PresentForwardAsync(owner, CommitModal, CancellationToken.None);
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
    /// Shows a modeless page above the current one with the host's default settings, without a transition.
    /// </summary>
    /// <param name="page">The navigation entry to use.</param>
    /// <exception cref="InvalidOperationException">The page is already open as a modal or another page change is awaiting its transition.</exception>
    public void Show(TPage page) => Show(page, Defaults);

    /// <summary>
    /// Shows a modeless page above the current one, without a transition.
    /// </summary>
    /// <param name="page">The navigation entry to use.</param>
    /// <param name="options">Navigation settings. A property left null uses push history or weak view caching.</param>
    /// <exception cref="InvalidOperationException">The page is already open as a modal or another page change is awaiting its transition.</exception>
    public void Show(TPage page, ShowOptions options)
    {
        if (!_handingOff)
        {
            ThrowIfPresenting();
        }
        Commit(page, options);
    }

    /// <summary>
    /// Shows a modeless page above the current one at the handoff of the host's transition.
    /// Closing the source before the handoff cancels the request.
    /// Presentation callbacks can use synchronous Show during the handoff.
    /// </summary>
    /// <param name="page">The navigation entry to use.</param>
    /// <param name="source">The view that requested the page, or null.</param>
    /// <param name="options">Navigation settings. A property left null uses push history or weak view caching.</param>
    /// <param name="token">Cancels the request before the handoff.</param>
    /// <exception cref="InvalidOperationException">The page is already open as a modal or another page change is awaiting its transition.</exception>
    /// <exception cref="OperationCanceledException">The request was canceled or its source closed before handoff, or the host closed during the transition.</exception>
    public Task ShowAsync(TPage page, IView? source, ShowOptions options, CancellationToken token) =>
        PresentForwardAsync(source, () => Commit(page, options), token);

    // The source can cancel the opening until the host hands off to the new page.
    private async Task PresentForwardAsync(IView? source, Func<bool> commit, CancellationToken token)
    {
        ThrowIfPresenting();
        using var lifetime = source == null ? null : new DialogLifetime(source, token);
        using var presentation = CancellationTokenSource.CreateLinkedTokenSource(_clearLifetime.Token);
        using var request = (lifetime?.Token ?? token).Register(presentation.Cancel);
        await PresentAsync(CommitShow, forward: true, presentation.Token);

        bool CommitShow()
        {
            request.Dispose();
            presentation.Token.ThrowIfCancellationRequested();
            lifetime?.StopObservingOwner();
            return commit();
        }
    }

    // Awaits the host's animation and allows exactly one handoff.
    private async Task<bool> PresentAsync(Func<bool> commit, bool forward, CancellationToken token)
    {
        var accepting = true;
        var committed = false;
        _presenting = true;
        try
        {
            token.ThrowIfCancellationRequested();
            if (Transition is not { } transition)
            {
                return Handoff();
            }
            await transition.TransitionAsync(Handoff, forward, token);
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

    // A transition surface plays one page change at a time.
    private void ThrowIfPresenting()
    {
        if (_presenting)
        {
            throw new InvalidOperationException("Another page change is in progress.");
        }
    }

    // Presents the destination before applying its history policy.
    private bool Commit(TPage page, ShowOptions options)
    {
        var previousCache = page.CacheView;
        page.CacheView = options.CacheView ?? NavigationCacheMode.WeakCache;
        var outgoing = Current;
        var reset = options.History == NavigationHistoryAction.Reset;
        try
        {
            ShowCore(page, null, reset);
        }
        catch
        {
            page.CacheView = previousCache;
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
            return false;
        }
        if (reset && ReferenceEquals(Current, page) && _stack.Count > 1)
        {
            RemovePages(_stack.Take(_stack.Count - 1).Reverse().ToArray(), completed: null);
        }
        else if (options.History == NavigationHistoryAction.Replace && outgoing != null && !ReferenceEquals(outgoing, page) && IsOpen(outgoing) &&
            outgoing.Completion == null && !OwnsModal(outgoing))
        {
            RemovePages([outgoing], outgoing);
        }
        return ReferenceEquals(Current, page);
    }

    // Releases hidden native views of entries presented without view caching.
    private void ReleaseInactiveViews()
    {
        foreach (var page in _stack.ToArray())
        {
            if (page.CacheView == NavigationCacheMode.NoCache && page.Ref is { } view && !ReferenceEquals(_host.CurrentView, view))
            {
                page.ReleaseView();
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
        if (view != null && ReferenceEquals(previous, page) && IsOpen(page))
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
            return Task.CompletedTask;
        }

        page.Owner = owner;
        var completion = owner == null ? null : new TaskCompletionSource<bool>();
        page.Completion = completion;
        Present(page, view, previous);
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
            // A modal opening, or a model awaiting a modal result, gets its own entry.
            var existing = FindOpenView(page.ViewModel);
            return owner != null || existing?.Completion != null ? null : existing;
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
            _host.CurrentView = view;
            if (IsOpen(page))
            {
                page.NotifyLoaded();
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
    /// Brings an open page forward when it has no modal children.
    /// </summary>
    /// <param name="viewModel">The view model to associate with the view.</param>
    public bool Activate(INotifyPropertyChanged viewModel)
    {
        var page = FindOpenView(viewModel);
        if (page == null || OwnsModal(page))
        {
            return false;
        }
        if (ReferenceEquals(page, Current) && page.IsVisible)
        {
            return true;
        }

        var view = page.Realize();
        if (!IsOpen(page) || OwnsModal(page))
        {
            return false;
        }
        page.PrepareToReveal(view);
        if (!IsOpen(page) || OwnsModal(page))
        {
            return false;
        }
        Present(page, view, page);
        return true;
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
        if (back && _presenting && Transition != null)
        {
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
            try
            {
                if (request != page && request.HasSeparateCloseHandler(page) && !await request.ConfirmAsync())
                {
                    return false;
                }
                foreach (var entry in removed)
                {
                    if (!await entry.ConfirmAsync())
                    {
                        return false;
                    }
                }
            }
            catch (OperationCanceledException) when (!IsOpen(page))
            {
                // Retiring the page can cancel the modal dialog used to confirm its close.
                return false;
            }
            if (back && _presenting && Transition != null)
            {
                return false;
            }
            if ((back || page.Completion != null) && !_presenting && Transition != null &&
                _stack.Count > removed.Length && CanPop && ReferenceEquals(Current, page))
            {
                var token = _clearLifetime.Token;
                try
                {
                    return await PresentAsync(CommitClose, forward: false, token);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    return false;
                }
            }
            return CommitClose();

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

    // Commits a close only while its confirmed set of pages is still valid.
    private bool RemovePages(TPage[] removed, TPage? completed, bool back = false)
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
                if (entry == completed)
                {
                    completion?.TrySetResult(true);
                }
                else
                {
                    completion?.TrySetCanceled();
                }
            }
        }
        if (failure != null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
        return true;

        // Binding can change the approved pages or leave Back without a page to return to.
        bool CanRemove() =>
            completed == null || (IsOpen(completed) &&
                                  (!back || (_stack.Count > removed.Length && ReferenceEquals(Current, completed))) &&
                                  removed.SequenceEqual(PagesToClose(completed)));

        // A survivor is the last page outside the group already approved for closure.
        TPage? FindSurvivor() => _stack.FindLast(x => !removed.Contains(x));
    }
}
