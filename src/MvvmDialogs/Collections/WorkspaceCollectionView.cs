using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
// ReSharper disable SuspiciousTypeConversion.Global

namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// Manages open ViewModels independently of their tab, panel, or template.
/// </summary>
/// <typeparam name="T">The ViewModel type.</typeparam>
/// <remarks>Perform mutations and model requests on the workspace UI thread.</remarks>
public class WorkspaceCollectionView<T> : SortedCollectionViewBase<T>, IWorkspaceCollectionView<T>
    where T : class, INotifyPropertyChanged
{
    private readonly Dictionary<T, Opening> _openings = new(ItemIdentity.Instance);
    private readonly Queue<Action> _lifecycleCallbacks = new();
    private SourceActivity _sourceActivity;

    /// <summary>
    /// Creates an empty workspace in manual order.
    /// </summary>
    public WorkspaceCollectionView()
        : base(Array.Empty<T>())
    {
    }

    // Follows a writable collection.
    private WorkspaceCollectionView(ObservableCollection<T> source)
        : base(new ReadOnlyCollection<T>(source.CheckNotNull()), source, writableSource: source) { }

    /// <summary>
    /// Tracks the ViewModels in a writable source and applies workspace edits to it.
    /// Call Dispose() when you finish using the workspace to release the source and open ViewModels.
    /// </summary>
    /// <param name="source">The collection to follow and edit on the workspace UI thread.</param>
    /// <remarks>Use <see cref="RequestCloseAsync(T)"/> for vetoable removal. Direct source removal ends the opening.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
    public static WorkspaceCollectionView<T> From(ObservableCollection<T> source)
    {
        var workspace = new WorkspaceCollectionView<T>(source);
        try
        {
            workspace.ReconcileSource();
            workspace.RunLifecycleCallbacks();
            return workspace;
        }
        catch (Exception error)
        {
            ViewRegistration.Rollback(workspace, error);
            throw;
        }
    }

    /// <inheritdoc />
    public void Add(T item)
    {
        item.CheckNotNull();
        EnsureCanEditSource();
        if (_openings.ContainsKey(item))
        {
            return;
        }

        var opening = new Opening(this, item);
        try
        {
            opening.Attach();
            EditSource(() => SourceItems.Add(item));
            opening.Load();
        }
        catch
        {
            if (opening.IsOpen)
            {
                opening.Discard();
            }
            throw;
        }
    }

    /// <summary>
    /// Adds a snapshot of the supplied ViewModels in order, applying <see cref="Add"/> to each.
    /// If an add fails, earlier successful additions remain in the workspace.
    /// </summary>
    /// <param name="items">The ViewModels to append to the source.</param>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> or one of its elements is null.</exception>
    public void AddRange(IEnumerable<T> items)
    {
        EnsureCanEditSource();
        foreach (var item in items.CheckNotNull().ToArray())
        {
            Add(item);
        }
    }

    /// <inheritdoc />
    public void Move(int oldIndex, int newIndex)
    {
        EnsureCanEditSource();
        EditSource(() => MoveSource(oldIndex, newIndex));
    }

    /// <inheritdoc />
    public Task<bool> RequestCloseAsync(T item) =>
        _openings.TryGetValue(item.CheckNotNull(), out var opening) ? opening.RequestCloseAsync() : Task.FromResult(false);

    /// <inheritdoc />
    public async Task<bool> RequestCloseAllAsync()
    {
        var openings = Source.Select(x => x != null && _openings.TryGetValue(x, out var opening) ? opening : null)
            .ToArray();
        foreach (var opening in openings)
        {
            if (opening is { IsOpen: true } && !await opening.RequestCloseAsync() && opening.IsOpen)
            {
                return false;
            }
        }
        return Source.Count == 0;
    }

    /// <summary>
    /// Releases the workspace's openings and subscriptions while preserving the source collection.
    /// </summary>
    public override void Dispose()
    {
        if (!IsSourceAttached)
        {
            return;
        }
        try
        {
            base.Dispose();
        }
        finally
        {
            try
            {
                foreach (var opening in _openings.Values.ToArray())
                {
                    opening.Detach();
                }
            }
            finally
            {
                RunLifecycleCallbacks();
            }
        }
    }

    /// <summary>
    /// Reconciles workspace membership before publishing a source change.
    /// </summary>
    protected override void ApplySourceChange(NotifyCollectionChangedEventArgs args)
    {
        var previous = _sourceActivity;
        _sourceActivity = SourceActivity.Notifying;
        try
        {
            if (args.Action != NotifyCollectionChangedAction.Move)
            {
                ReconcileSource();
            }
            base.ApplySourceChange(args);
        }
        finally
        {
            try
            {
                if (previous == SourceActivity.Idle)
                {
                    RunLifecycleCallbacks();
                }
            }
            finally
            {
                _sourceActivity = previous;
            }
        }
    }

    // Registers each instance once and retires it when its last occurrence leaves the source.
    private void ReconcileSource()
    {
        if (!IsSourceAttached)
        {
            return;
        }
        var items = Source.Where(x => x != null).ToArray();
        var present = new HashSet<T>(items, ItemIdentity.Instance);
        foreach (var entry in _openings.ToArray())
        {
            if (present.Contains(entry.Key))
            {
                entry.Value.MarkPresent();
            }
            else
            {
                entry.Value.Detach();
            }
        }
        foreach (var item in items)
        {
            if (!_openings.ContainsKey(item))
            {
                var opening = new Opening(this, item, wasPresent: true);
                opening.Attach();
                _lifecycleCallbacks.Enqueue(opening.Load);
            }
        }
    }

    // Finishes lifecycle callbacks after workspace edits leave the source's notification.
    private void EditSource(Action edit)
    {
        var previous = _sourceActivity;
        _sourceActivity = SourceActivity.Editing;
        try
        {
            edit();
        }
        catch
        {
            // An observer can throw after the source has committed the edit.
            ReconcileSource();
            throw;
        }
        finally
        {
            _sourceActivity = previous;
            if (previous == SourceActivity.Idle)
            {
                RunLifecycleCallbacks();
            }
        }
    }

    // Drains lifecycle callbacks even when one model reports a failure.
    private void RunLifecycleCallbacks()
    {
        ExceptionDispatchInfo? firstFailure = null;
        while (_lifecycleCallbacks.Count > 0)
        {
            try
            {
                _lifecycleCallbacks.Dequeue()();
            }
            catch (Exception error)
            {
                firstFailure ??= ExceptionDispatchInfo.Capture(error);
            }
        }
        firstFailure?.Throw();
    }

    // Source listeners can request removal outside the workspace's own notification.
    private async Task<bool> WaitForSourceNotificationAsync(bool beforeRemoval = false)
    {
        if (beforeRemoval || _sourceActivity == SourceActivity.Notifying)
        {
            var context = SynchronizationContext.Current;
            if (context != null && context.GetType() != typeof(SynchronizationContext))
            {
                await Task.Yield();
            }
        }
        return _sourceActivity != SourceActivity.Notifying;
    }

    // Source notifications are synchronous and the source can reject reentrant edits.
    private void EnsureCanEditSource()
    {
        if (!IsSourceAttached)
        {
            throw new ObjectDisposedException(GetType().Name);
        }
        if (_sourceActivity == SourceActivity.Notifying)
        {
            throw new InvalidOperationException("Edit the workspace after the current source notification.");
        }
    }

    // Tracks whether model callbacks can safely change the source.
    private enum SourceActivity
    {
        Idle,
        Editing,
        Notifying
    }

    // The opening survives selection changes and identifies late completions after a reopen.
    private sealed class Opening(WorkspaceCollectionView<T> workspace, T item, bool wasPresent = false)
    {
        private TaskCompletionSource<bool>? _pending;
        private bool _wasPresent = wasPresent;
        private bool _notifyClosed = true;

        // Gets whether this opening is still registered.
        internal bool IsOpen => workspace._openings.TryGetValue(item, out var current) && ReferenceEquals(current, this);

        // Records that the source admitted this opening.
        internal void MarkPresent() => _wasPresent = true;

        // Registers the opening and attaches the ViewModel's requests.
        internal void Attach()
        {
            workspace._openings.Add(item, this);
            if (item is ICloseable closeable)
            {
                closeable.RequestClose += OnCloseRequested;
            }
            if (item is IActivable activable)
            {
                activable.RequestActivate += OnActivateRequested;
            }
        }

        // Loads this opening if it still belongs to the workspace.
        internal void Load()
        {
            if (IsOpen && item is IViewLoaded loaded)
            {
                loaded.OnLoaded();
            }
        }

        // Route close requests through the same pending decision as the collection API.
        private async void OnCloseRequested(object? sender, EventArgs args) => await RequestCloseAsync();

        // Select the requesting instance when it appears in the visible list.
        private void OnActivateRequested(object? sender, EventArgs args)
        {
            var position = FindItem(workspace);
            if (position >= 0)
            {
                workspace.CurrentPosition = position;
            }
        }

        // Starts a close request or returns the one already awaiting confirmation.
        // True if this opening closes.
        internal Task<bool> RequestCloseAsync()
        {
            if (_pending != null)
            {
                return _pending.Task;
            }
            if (!IsOpen)
            {
                return Task.FromResult(false);
            }
            // Publish the request before running a callback that can request closure again.
            var pending = _pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _ = CloseAsync(pending);
            return pending.Task;
        }

        // Commit removal only while the approved opening is still active.
        private async Task CloseAsync(TaskCompletionSource<bool> pending)
        {
            var closed = false;
            try
            {
                var canConfirm = await workspace.WaitForSourceNotificationAsync() && IsOpen;
                var approved = canConfirm && (item is not IViewClosing closing || await CloseCoordinator.ConfirmModelClosingAsync(closing));
                if (approved && await workspace.WaitForSourceNotificationAsync(beforeRemoval: true) && IsOpen)
                {
                    Remove();
                    closed = !IsOpen;
                }
            }
            catch (OperationCanceledException)
            {
                _pending = null;
                pending.TrySetCanceled();
                return;
            }
            catch (Exception error)
            {
                _pending = null;
                pending.TrySetException(error);
                return;
            }
            // Release the request before callers can retry after a veto.
            _pending = null;
            pending.TrySetResult(closed);
        }

        // Rolls back an unsuccessful workspace add.
        internal void Discard()
        {
            _notifyClosed = false;
            if (_wasPresent)
            {
                Remove();
            }
            else
            {
                Detach();
            }
        }

        // Removes every occurrence in this opening and leaves equal but distinct instances alone.
        private void Remove() => workspace.EditSource(() =>
        {
            var source = workspace.SourceItems;
            while (IsOpen)
            {
                var index = FindItem(workspace.Source);
                if (index < 0)
                {
                    break;
                }
                source.RemoveAt(index);
            }
        });

        // Finds this exact ViewModel in source or display order.
        private int FindItem(IReadOnlyList<T> items)
        {
            for (var index = 0; index < items.Count; index++)
            {
                if (ReferenceEquals(items[index], item))
                {
                    return index;
                }
            }
            return -1;
        }

        // Ends this opening and queues its close callback after the visible list updates.
        internal void Detach()
        {
            workspace._openings.Remove(item);
            if (item is ICloseable closeable)
            {
                closeable.RequestClose -= OnCloseRequested;
            }
            if (item is IActivable activable)
            {
                activable.RequestActivate -= OnActivateRequested;
            }
            if (_wasPresent && _notifyClosed && item is IViewClosed closed)
            {
                workspace._lifecycleCallbacks.Enqueue(closed.OnClosed);
            }
            if (!workspace.IsSourceAttached && _pending is { } pending)
            {
                workspace._lifecycleCallbacks.Enqueue(() => pending.TrySetResult(false));
            }
        }
    }

    // Membership distinguishes ViewModels that compare equal.
    private class ItemIdentity : IEqualityComparer<T>
    {
        internal static ItemIdentity Instance { get; } = new();
        public bool Equals(T? x, T? y) => ReferenceEquals(x, y);
        public int GetHashCode(T obj) => RuntimeHelpers.GetHashCode(obj);
    }
}
