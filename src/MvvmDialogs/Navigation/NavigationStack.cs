using System.Runtime.ExceptionServices;
using HanumanInstitute.MvvmDialogs.Private;

namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Tracks navigation order, modal owners and pending close decisions for a single host.
/// </summary>
public class NavigationStack<TPage, TView>
    where TPage : NavigationPage<TView>
    where TView : class
{
    private readonly List<TPage> _stack = [];
    private readonly INavigationSurface<TView> _host;

    /// <summary>
    /// Attaches an empty history to its presentation surface.
    /// </summary>
    /// <param name="host">The surface that presents navigation entries.</param>
    public NavigationStack(INavigationSurface<TView> host)
    {
        _host = host.CheckNotNull();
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

    // Cancels a presentation that failed before the host could complete it.
    internal void Abandon(TPage page) => RemovePages(PagesToClose(page, returnToOwner: false), completed: null);

    /// <summary>
    /// Retires every entry and cancels pending modal results when the host closes.
    /// </summary>
    public void Clear() => RemovePages(_stack.ToArray(), completed: null);

    // Confirms closure of the open pages before the host window closes.
    // True if the same set of pages approved closure.
    internal async Task<bool> ConfirmCloseAllAsync()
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
    /// Presents a page and, when an owner is supplied, waits for its modal result.
    /// </summary>
    /// <param name="page">The navigation entry to use.</param>
    /// <param name="owner">The owner of the view or dialog.</param>
    public Task Present(TPage page, IView? owner)
    {
        var managedOwner = owner as TPage;
        if (managedOwner == null || !IsOpen(managedOwner))
        {
            managedOwner = owner?.ViewModel is { } model ? FindOpenView(model) : null;
            owner = managedOwner ?? owner;
        }
        var previous = FindReplaceablePage();
        // Keep compatible live content when replacing an entry, even if it stays behind a modal.
        if (page.Ref == null && previous?.Ref is { } reusable && reusable.GetType() == page.ViewDef.ViewType)
        {
            page.Ref = reusable;
        }
        // A covered page can be replaced without creating its view. Otherwise binding can change history.
        var view = previous != null && OwnsModal(previous) ? null : page.Realize();
        if (managedOwner != null && !IsOpen(managedOwner))
        {
            owner = FindOpenView(managedOwner.ViewModel) ??
                    throw new InvalidOperationException("The dialog owner is not open.");
        }
        previous = FindReplaceablePage();
        var previousIndex = previous == null ? -1 : _stack.IndexOf(previous);
        if (previous != null && previous != page)
        {
            page.ContinueOpeningFrom(previous);
        }
        if (previous != null && OwnsModal(previous))
        {
            _stack[previousIndex] = page;
            ReparentChildren(previous, page);
            if (previous != page)
            {
                previous.NotifyClosed(notifyModel: false);
            }
            return Task.CompletedTask;
        }

        var previousView = _host.CurrentView;
        var previousViewPage = previous != null && previousView != null
            ? _stack.FindLast(entry => ReferenceEquals(entry.Ref, previousView))
            : null;
        // A load callback can remove earlier entries before we need their relative order.
        var predecessors = previous == null ? null : new HashSet<TPage>(_stack.Take(previousIndex));
        if (previous != null)
        {
            _stack.RemoveAt(previousIndex);
        }
        page.Owner = owner;
        var completion = owner == null ? null : new TaskCompletionSource<bool>();
        page.Completion = completion;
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
        return completion?.Task ?? Task.CompletedTask;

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

        // Recheck the page by model after binding because the original entry may have changed.
        TPage? FindReplaceablePage()
        {
            var existing = FindOpenView(page.ViewModel);
            if ((existing != null && (owner != null || existing.Completion != null)) || ReferenceEquals(page, owner))
            {
                throw new InvalidOperationException("Dialog is already shown.");
            }
            return existing;
        }

        void ReparentChildren(TPage from, TPage to)
        {
            foreach (var child in _stack.Where(x => ReferenceEquals(x.Owner, from)))
            {
                child.Owner = to;
            }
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
        if (!ReferenceEquals(page, Current))
        {
            _stack.Remove(page);
            _stack.Add(page);
        }
        _host.CurrentView = view;
        if (IsOpen(page))
        {
            page.NotifyLoaded();
        }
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
            if (removed.Any(page => page.IsVisible))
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
        TPage? FindSurvivor() => _stack.FindLast(page => !removed.Contains(page));
    }
}
