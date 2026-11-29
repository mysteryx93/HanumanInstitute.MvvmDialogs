using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// Maintains a sorted or filtered display of an owned list and reconciles selection.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
public abstract class SortedCollectionViewBase<T> : CollectionViewBase<T>, ISortedCollectionView<T>
{
    private IReadOnlyList<T> _items;
    private Predicate<T>? _filter;
    private IComparer<T>? _comparer;

    // Copies the initial items and selects the first item when available.
    // The initial items in source order.
    protected SortedCollectionViewBase(IEnumerable<T> items)
    {
        SourceItems = new(items);
        _items = SourceItems;
        InitializeSelection(_items);
        SourceItems.CollectionChanged += (_, args) => SetProjection(_filter, _comparer, args);
        Source = new ReadOnlyObservableCollection<T>(SourceItems);
    }

    // Gets the owned items in source order.
    private protected ObservableItems<T> SourceItems { get; }

    /// <inheritdoc />
    public IReadOnlyList<T> Source { get; }

        protected override IReadOnlyList<T> Items => _items;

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
    public void Move(int oldIndex, int newIndex)
    {
        if ((uint)oldIndex >= (uint)SourceItems.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(oldIndex));
        }
        if ((uint)newIndex >= (uint)SourceItems.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(newIndex));
        }
        if (oldIndex != newIndex)
        {
            SourceItems.Move(oldIndex, newIndex);
        }
    }

    // Build the projection before publishing it so a failing predicate leaves the previous view intact.
    private void SetProjection(Predicate<T>? filter, IComparer<T>? comparer, NotifyCollectionChangedEventArgs? change = null)
    {
        var unshaped = filter == null && comparer == null;
        IReadOnlyList<T> items = unshaped ? SourceItems : ProjectItems(filter, comparer);
        _filter = filter;
        _comparer = comparer;
        var forwardChange = unshaped && change != null;
        var unchanged = !forwardChange && (ReferenceEquals(_items, items) ||
                                           (_items is T[] previous && Matches(previous, items)));
        _items = items;
        if (unchanged)
        {
            return;
        }
        ItemsChanged(forwardChange ? change! : new(NotifyCollectionChangedAction.Reset));
    }

    // Take a snapshot of the visible rows in display order.
    private T[] ProjectItems(Predicate<T>? filter, IComparer<T>? comparer)
    {
        IEnumerable<T> query = SourceItems;
        if (filter != null)
        {
            query = query.Where(filter.Invoke);
        }
        if (comparer != null)
        {
            query = query.OrderBy(item => item, comparer);
        }
        return query.ToArray();
    }

    // A fresh projection can leave all the visible items in exactly the same order.
    private static bool Matches(T[] previous, IReadOnlyList<T> items)
    {
        if (previous.Length != items.Count)
        {
            return false;
        }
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
