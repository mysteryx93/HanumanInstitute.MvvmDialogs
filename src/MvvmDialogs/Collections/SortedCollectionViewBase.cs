using System.Collections.ObjectModel;
using System.Collections.Specialized;
using HanumanInstitute.MvvmDialogs.Private;

namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// Maintains a sorted or filtered display of a list and reconciles selection.
/// The list is owned unless a read-only collection is supplied to follow.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
public abstract class SortedCollectionViewBase<T> : CollectionViewBase<T>, ISortedCollectionView<T>
{
    private readonly ObservableItems<T>? _owned;
    private ReadOnlyObservableCollection<T>? _wrapped;
    private IReadOnlyList<T> _items;
    private Predicate<T>? _filter;
    private IComparer<T>? _comparer;

    /// <summary>
    /// Copies the initial items and selects the first item when available.
    /// </summary>
    /// <param name="items">The initial items in source order.</param>
    protected SortedCollectionViewBase(IEnumerable<T> items)
    {
        _owned = new(items);
        Source = new ReadOnlyObservableCollection<T>(_owned);
        _items = Source;
        InitializeSelection(_items);
        _owned.CollectionChanged += SourceChanged;
    }

    // Follows a collection owned elsewhere.
    private protected SortedCollectionViewBase(ReadOnlyObservableCollection<T> source)
    {
        _wrapped = source.CheckNotNull();
        Source = source;
        _items = Source;
        InitializeSelection(_items);
        ((INotifyCollectionChanged)source).CollectionChanged += SourceChanged;
    }

    // Gets the owned items in source order.
    private protected ObservableCollection<T> SourceItems => _owned ??
        throw new InvalidOperationException("This view follows a read-only collection; edit the collection's owner instead.");

    /// <inheritdoc />
    public IReadOnlyList<T> Source { get; private set; }

    /// <summary>
    /// Gets the filtered and sorted items the view exposes.
    /// </summary>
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

    /// <summary>
    /// Moves an owned item in source order.
    /// </summary>
    /// <param name="oldIndex">The original source index.</param>
    /// <param name="newIndex">The destination source index.</param>
    private protected void MoveSource(int oldIndex, int newIndex)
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

    // Detaches from the source and retains a snapshot.
    private protected void StopFollowing()
    {
        if (_wrapped != null)
        {
            ((INotifyCollectionChanged)_wrapped).CollectionChanged -= SourceChanged;
            _wrapped = null;
            Source = Array.AsReadOnly(Source.ToArray());
            if (_filter == null && _comparer == null) { _items = Source; }
            OnPropertyChanged(nameof(Source));
        }
    }

    /// <summary>
    /// Adds a batch to the owned source.
    /// </summary>
    /// <param name="items">The items to append.</param>
    private protected void AddSourceRange(IEnumerable<T> items)
    {
        _ = SourceItems;
        _owned!.AddRange(items);
    }

    // Reproject after every change to the source.
    private void SourceChanged(object? sender, NotifyCollectionChangedEventArgs args) => SetProjection(_filter, _comparer, args);

    // Build the projection before publishing it so a failing predicate leaves the previous view intact.
    private void SetProjection(Predicate<T>? filter, IComparer<T>? comparer, NotifyCollectionChangedEventArgs? change = null)
    {
        var unshaped = filter == null && comparer == null;
        var items = unshaped ? Source : ProjectItems(filter, comparer);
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
        IEnumerable<T> query = Source;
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
        if (previous.Length != items.Count) { return false; }
        return !previous.Where((t, index) => !SameItem(t, items[index])).Any();
    }
}
