using System.Runtime.CompilerServices;
using HanumanInstitute.MvvmDialogs.Private;

namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// Manages open ViewModels independently of their tab, panel, or template.
/// </summary>
/// <typeparam name="T">The ViewModel type.</typeparam>
/// <remarks>Perform mutations and model requests on the workspace UI thread.</remarks>
public class WorkspaceCollectionView<T> : SortedCollectionViewBase<T>, IWorkspaceCollectionView<T>
    where T : class, INotifyPropertyChanged
{
    private readonly ConditionalWeakTable<T, Opening> _openings = new();

    /// <summary>
    /// Creates an empty workspace in manual order.
    /// </summary>
    public WorkspaceCollectionView()
        : base(Array.Empty<T>())
    {
    }

    /// <inheritdoc />
    /// <exception cref="ArgumentNullException"><paramref name="item"/> is null.</exception>
    public void Add(T item)
    {
        item.CheckNotNull();
        if (_openings.TryGetValue(item, out _))
        {
            return;
        }

        var opening = new Opening(this, item);
        _openings.Add(item, opening);
        try
        {
            opening.Subscribe();
            SourceItems.Add(item);
            if (opening.IsOpen && item is IViewLoaded loaded)
            {
                loaded.OnLoaded();
            }
        }
        catch
        {
            if (opening.IsOpen)
            {
                opening.Remove(notifyClosed: false);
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
    public override void AddRange(IEnumerable<T> items)
    {
        foreach (var item in items.CheckNotNull().ToArray())
        {
            Add(item);
        }
    }

    /// <inheritdoc />
    /// <exception cref="ArgumentNullException"><paramref name="item"/> is null.</exception>
    public Task<bool> RequestCloseAsync(T item) =>
        _openings.TryGetValue(item.CheckNotNull(), out var opening) ? opening.RequestCloseAsync() : Task.FromResult(false);

    /// <inheritdoc />
    public async Task<bool> RequestCloseAllAsync()
    {
        var openings = SourceItems.Select(item => _openings.TryGetValue(item, out var opening) ? opening : null).ToArray();
        foreach (var opening in openings)
        {
            if (opening is { IsOpen: true } && !await opening.RequestCloseAsync())
            {
                return false;
            }
        }
        return SourceItems.Count == 0;
    }

    // The opening survives selection changes and identifies late completions after a reopen.
    private sealed class Opening(WorkspaceCollectionView<T> workspace, T item)
    {
        private Task<bool>? _pending;

        // Gets whether this opening is still registered.
        internal bool IsOpen => workspace._openings.TryGetValue(item, out var current) && ReferenceEquals(current, this);

        // Attaches the ViewModel's requests for this opening.
        internal void Subscribe()
        {
            if (item is ICloseable closeable)
            {
                closeable.RequestClose += OnCloseRequested;
            }
            if (item is IActivable activable)
            {
                activable.RequestActivate += OnActivateRequested;
            }
        }

        // Route close requests through the same pending decision as the collection API.
        private async void OnCloseRequested(object? sender, EventArgs args) => await RequestCloseAsync();

        // Select the requesting instance when it appears in the visible list.
        private void OnActivateRequested(object? sender, EventArgs args)
        {
            for (var i = 0; i < workspace.Count; i++)
            {
                if (ReferenceEquals(workspace[i], item))
                {
                    workspace.CurrentPosition = i;
                    return;
                }
            }
        }

        // Starts a close request or returns the one already awaiting confirmation.
        // True if this opening closes.
        internal Task<bool> RequestCloseAsync()
        {
            if (_pending != null)
            {
                return _pending;
            }
            // Publish the request before running a callback that can request closure again.
            var completion = new TaskCompletionSource<Task<bool>>();
            var pending = _pending = completion.Task.Unwrap();
            completion.SetResult(CloseAsync());
            return pending;
        }

        // Commit removal only while the approved opening is still active.
        private async Task<bool> CloseAsync()
        {
            try
            {
                if (!IsOpen || (item is IViewClosing closing && !await CloseCoordinator.ConfirmModelClosingAsync(closing)))
                {
                    return false;
                }
                if (!IsOpen)
                {
                    return false;
                }
                Remove(notifyClosed: true);
                return true;
            }
            finally
            {
                _pending = null;
            }
        }

        // Removes the item and releases its registration when it leaves the source.
        // Whether removal completes a successful opening.
        internal void Remove(bool notifyClosed)
        {
            var position = OpenPosition();
            try
            {
                if (position >= 0)
                {
                    workspace.SourceItems.RemoveAt(position);
                }
            }
            finally
            {
                if (OpenPosition() < 0)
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
                    if (notifyClosed && position >= 0 && item is IViewClosed closed)
                    {
                        closed.OnClosed();
                    }
                }
            }
        }

        // The source can contain distinct models that compare equal.
        private int OpenPosition()
        {
            for (var index = 0; index < workspace.SourceItems.Count; index++)
            {
                if (ReferenceEquals(workspace.SourceItems[index], item))
                {
                    return index;
                }
            }
            return -1;
        }
    }
}
