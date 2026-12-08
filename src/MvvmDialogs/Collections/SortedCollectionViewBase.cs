using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// Maintains a sorted or filtered display of a list and reconciles selection.
/// Owns its source or follows an observable list.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
public abstract class SortedCollectionViewBase<T> : CollectionViewBase<T>, ISortedCollectionView<T>
{
    private T[]? _projection;
    private Predicate<T>? _filter;
    private IComparer<T>? _comparer;

    /// <summary>
    /// Copies the initial items and selects the first item when available.
    /// </summary>
    /// <param name="items">The initial items in source order.</param>
    protected SortedCollectionViewBase(IEnumerable<T> items)
    {
        var source = new ObservableItems<T>(items);
        ObserveOwnedSource(source, new ReadOnlyObservableCollection<T>(source));
    }

    /// <summary>
    /// Follows source notifications and uses the supplied list for edits.
    /// </summary>
    /// <param name="source">The source items in their original order.</param>
    /// <param name="notifications">The source's collection change notifications.</param>
    /// <param name="writableSource">The same source for edits, or null for a read-only source.</param>
    protected SortedCollectionViewBase(IReadOnlyList<T> source, INotifyCollectionChanged notifications, ObservableCollection<T>? writableSource = null)
        => ObserveSource(source, notifications, writableSource);

    /// <inheritdoc />
    public IReadOnlyList<T> Source => SourceInOrder;

    /// <summary>
    /// Gets the filtered and sorted items the view exposes.
    /// </summary>
    protected override IReadOnlyList<T> Items => _projection ?? Source;

    /// <inheritdoc />
    public Predicate<T>? Filter
    {
        get => _filter;
        set
        {
            if (value == _filter)
            {
                return;
            }
            SetProjection(value, _comparer);
            OnPropertyChanged(nameof(Filter));
        }
    }

    /// <inheritdoc />
    public IComparer<T>? Comparer
    {
        get => _comparer;
        set
        {
            if (ReferenceEquals(value, _comparer))
            {
                return;
            }
            SetProjection(_filter, value);
            OnPropertyChanged(nameof(Comparer));
        }
    }

    /// <inheritdoc />
    public void Refresh() => SetProjection(_filter, _comparer);

    /// <inheritdoc />
    public override void Dispose()
    {
        _projection = null;
        _filter = null;
        _comparer = null;
        base.Dispose();
    }

    /// <summary>
    /// Moves an item in source order.
    /// </summary>
    /// <param name="oldIndex">The original source index.</param>
    /// <param name="newIndex">The destination source index.</param>
    /// <exception cref="ArgumentOutOfRangeException">Either index is outside the source.</exception>
    /// <exception cref="NotSupportedException">The source is read-only.</exception>
    /// <exception cref="ObjectDisposedException">The view has been disposed.</exception>
    protected void MoveSource(int oldIndex, int newIndex)
    {
        var items = SourceItems;
        if ((uint)oldIndex >= (uint)items.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(oldIndex));
        }
        if ((uint)newIndex >= (uint)items.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(newIndex));
        }
        if (oldIndex != newIndex)
        {
            items.Move(oldIndex, newIndex);
        }
    }

    /// <summary>
    /// Updates the projection after the source changes, including changes to filtered-out items.
    /// </summary>
    /// <param name="args">The change reported by the source collection.</param>
    /// <remarks>Call the base implementation to update selection and publish the visible change.</remarks>
    protected override void ApplySourceChange(NotifyCollectionChangedEventArgs args) =>
        SetProjection(_filter, _comparer, args);

    // Build the projection before publishing it so a failing predicate leaves the previous view intact.
    private void SetProjection(Predicate<T>? filter, IComparer<T>? comparer, NotifyCollectionChangedEventArgs? change = null)
    {
        var projection = filter == null && comparer == null ? null : ProjectItems(filter, comparer);
        _filter = filter;
        _comparer = comparer;
        if (projection == null && change != null)
        {
            _projection = null;
            ItemsChanged(change);
            return;
        }

        var unchanged = _projection == null ? projection == null : Matches(_projection, projection ?? Source);
        _projection = projection;
        if (!unchanged)
        {
            ItemsChanged(new(NotifyCollectionChangedAction.Reset));
        }
    }

    // Take a snapshot of the visible rows in display order.
    private T[] ProjectItems(Predicate<T>? filter, IComparer<T>? comparer)
    {
        IEnumerable<T> query = Source;
        if (filter != null)
        {
            query = query.Where(filter.Invoke);
        }
        if (comparer != null)
        {
            query = query.OrderBy(x => x, comparer);
        }
        return query.ToArray();
    }

    // A fresh projection can leave all the visible items in exactly the same order.
    private static bool Matches(T[] previous, IReadOnlyList<T> items)
    {
        if (previous.Length != items.Count) { return false; }
        for (var index = 0; index < previous.Length; index++)
        {
            if (!SameItem(previous[index], items[index]))
            {
                return false;
            }
        }
        return true;
    }
}
