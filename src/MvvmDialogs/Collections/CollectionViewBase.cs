using System.Collections.Specialized;

namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// Maintains selection over the visible items supplied by a collection view.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
public abstract class CollectionViewBase<T> : ICollectionView<T>, IList
{
    private int _position = -1;
    private T? _current;
    private int _count;
    private bool _publishingItems;
    private bool _selectionNeedsSync;

    // Gets the items in display order.
    protected abstract IReadOnlyList<T> Items { get; }

    /// <inheritdoc />
    public T this[int index] => Items[index];

    /// <inheritdoc />
    public int Count => Items.Count;

    /// <inheritdoc />
    public int CurrentPosition
    {
        get => _position;
        set => Select(Math.Max(-1, Math.Min(value, Count - 1)));
    }

    /// <inheritdoc />
    public T? CurrentItem
    {
        get => _current;
        set => Select(value is null ? -1 : FindPosition(value));
    }

    /// <inheritdoc />
    public abstract void AddRange(IEnumerable<T> items);

    /// <inheritdoc />
    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <inheritdoc />
    public IEnumerator<T> GetEnumerator() => Items.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    // XAML item controls use the non-generic list to index observable items.
    bool IList.IsReadOnly => true;
    bool IList.IsFixedSize => true;
    bool ICollection.IsSynchronized => false;
    object ICollection.SyncRoot => this;
    object? IList.this[int index] { get => Items[index]; set => throw new NotSupportedException(); }
    int IList.Add(object? value) => throw new NotSupportedException();
    void IList.Clear() => throw new NotSupportedException();
    void IList.Insert(int index, object? value) => throw new NotSupportedException();
    void IList.Remove(object? value) => throw new NotSupportedException();
    void IList.RemoveAt(int index) => throw new NotSupportedException();

    bool IList.Contains(object? value) => ((IList)this).IndexOf(value) >= 0;
    int IList.IndexOf(object? value) => value is T item ? FindPosition(item) :
        value is null && default(T) is null ? IndexOfItem(default) : -1;

    void ICollection.CopyTo(Array array, int index) =>
        (Items as ICollection ?? Items.ToArray()).CopyTo(array, index);

    // Sets the initial selection before observers can subscribe to the view.
    // The initial items in display order.
    protected void InitializeSelection(IReadOnlyList<T> items)
    {
        _count = items.Count;
        _position = _count == 0 ? -1 : 0;
        _current = _position < 0 ? default : items[_position];
    }

    // Publishes the visible change after reconciling item identity and position.
    // The change to the visible collection.
    protected void ItemsChanged(NotifyCollectionChangedEventArgs args)
    {
        var oldCount = _count;
        var oldPosition = _position;
        var oldItem = _current;
        _count = Count;
        var position = _position;
        if (position >= 0 && (position >= Count || !SameItem(Items[position], _current)))
        {
            var index = IndexOfItem(_current);
            position = index >= 0 ? index : Math.Min(position, Count - 1);
        }
        else if (position == -1 && oldCount == 0 && Count > 0)
        {
            position = 0;
        }
        SetSelection(position);

        // Selectors can write a temporary selection back while processing a Reset or Remove.
        var wasPublishing = _publishingItems;
        var resync = false;
        _publishingItems = true;
        try
        {
            if (oldCount != _count)
            {
                OnPropertyChanged(nameof(Count));
            }
            OnPropertyChanged("Item[]");
            CollectionChanged?.Invoke(this, args);
        }
        finally
        {
            _publishingItems = wasPublishing;
            if (!wasPublishing)
            {
                resync = _selectionNeedsSync;
                _selectionNeedsSync = false;
            }
        }
        if (!wasPublishing)
        {
            NotifySelection(oldPosition, oldItem, resync);
        }
    }

    // Raises a property change for bindings.
    // The name of the property that changed.
    protected virtual void OnPropertyChanged(string name) =>
        PropertyChanged?.Invoke(this, new(name));

    // Compares reference types by identity and value types by value.
    // The first item to compare.
    // The second item to compare.
    // True if both items represent the same selection.
    internal static bool SameItem(T? first, T? second) => typeof(T).IsValueType ? EqualityComparer<T>.Default.Equals(first!, second!) : ReferenceEquals(first, second);

    // Selection follows the same instance through inserts, moves, and refreshes.
    private int IndexOfItem(T? item)
    {
        for (var i = 0; i < Count; i++)
        {
            if (SameItem(Items[i], item))
            {
                return i;
            }
        }
        return -1;
    }

    // Prefer the exact instance before accepting an equal value supplied by a caller.
    private int FindPosition(T item)
    {
        var position = IndexOfItem(item);
        if (position >= 0 || typeof(T).IsValueType)
        {
            return position;
        }
        for (var index = 0; index < Count; index++)
        {
            if (EqualityComparer<T>.Default.Equals(Items[index], item))
            {
                return index;
            }
        }
        return -1;
    }

    // Ignore selection feedback until the control has processed the collection change.
    private void Select(int position)
    {
        if (_publishingItems)
        {
            _selectionNeedsSync |= position != _position;
            return;
        }
        var oldPosition = _position;
        var oldItem = _current;
        SetSelection(position);
        NotifySelection(oldPosition, oldItem, false);
    }

    // Update both fields before notifying observers.
    private void SetSelection(int position)
    {
        _position = position;
        _current = position >= 0 ? Items[position] : default;
    }

    // Reapply the reconciled selection after any temporary control selection.
    private void NotifySelection(int oldPosition, T? oldItem, bool resync)
    {
        if (resync || oldPosition != _position)
        {
            OnPropertyChanged(nameof(CurrentPosition));
        }
        if (resync || (oldPosition < 0) != (_position < 0) || !SameItem(oldItem, _current))
        {
            OnPropertyChanged(nameof(CurrentItem));
        }
    }
}
