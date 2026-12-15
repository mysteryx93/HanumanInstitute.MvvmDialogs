using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// Maintains selection over the visible items supplied by a collection view.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
public abstract class CollectionViewBase<T> : ICollectionView<T>, IList, IDisposable
{
    private ObservableItems<T>? _ownedSource;
    private INotifyCollectionChanged? _observedSource;
    private ObservableCollection<T>? _writableSource;
    private int _position = -1;
    private T? _current;
    private int _count;
    private bool _publishingItems;
    private int? _feedbackPosition;
    private T? _feedbackItem;

    /// <summary>
    /// Gets the items in display order.
    /// </summary>
    protected abstract IReadOnlyList<T> Items { get; }

    /// <inheritdoc />
    public T this[int index] => Items[index];

    /// <inheritdoc cref="IReadOnlyCollection{T}.Count"/>
    public int Count => Items.Count;

    /// <inheritdoc />
    public int CurrentPosition
    {
        get => _feedbackPosition ?? _position;
        set => Select(Math.Max(-1, Math.Min(value, Count - 1)));
    }

    /// <inheritdoc />
    public T? CurrentItem
    {
        get => _feedbackPosition.HasValue ? _feedbackItem : _current;
        set => Select(value is null ? -1 : FindPosition(Items, value));
    }

    /// <inheritdoc />
    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <inheritdoc />
    public IEnumerator<T> GetEnumerator() => Items.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>
    /// Detaches the view and clears its selection.
    /// </summary>
    public virtual void Dispose()
    {
        if (_observedSource == null) { return; }
        _observedSource.CollectionChanged -= OnSourceChanged;
        _observedSource = null;
        _ownedSource = null;
        _writableSource = null;
        SourceInOrder = Array.Empty<T>();
        InitializeSelection(SourceInOrder);
    }

    /// <summary>
    /// Gets the source items in their original order.
    /// </summary>
    protected IReadOnlyList<T> SourceInOrder { get; private set; } = Array.Empty<T>();

    /// <summary>
    /// Gets whether the view is observing its source.
    /// </summary>
    protected bool IsSourceAttached => _observedSource != null;

    /// <summary>
    /// Gets whether the source accepts edits from the view.
    /// </summary>
    protected bool CanEditSource => _writableSource != null;

    /// <summary>
    /// Gets the source used for write-through edits.
    /// </summary>
    /// <exception cref="NotSupportedException">The source is read-only.</exception>
    /// <exception cref="ObjectDisposedException">The view has been disposed.</exception>
    protected ObservableCollection<T> SourceItems => _writableSource ??
        (IsSourceAttached
            ? throw new NotSupportedException("Edit a read-only source through its owner.")
            : throw new ObjectDisposedException(GetType().Name));

    /// <summary>
    /// Observes a list owned by the view and uses it for batched additions.
    /// </summary>
    /// <param name="source">The owned collection to observe and edit.</param>
    /// <param name="items">The same items exposed in source order.</param>
    protected void ObserveOwnedSource(ObservableItems<T> source, IReadOnlyList<T> items)
    {
        _ownedSource = source;
        ObserveSource(items, source, writableSource: source);
    }

    /// <summary>
    /// Observes source changes and selects the first item. Call once during construction.
    /// </summary>
    /// <param name="items">The source items in their original order.</param>
    /// <param name="notifications">The change notifications for the source.</param>
    /// <param name="writableSource">The same source for edits, or null for a read-only source.</param>
    protected void ObserveSource(IReadOnlyList<T> items, INotifyCollectionChanged notifications, ObservableCollection<T>? writableSource = null)
    {
        SourceInOrder = items;
        _writableSource = writableSource;
        InitializeSelection(items);
        _observedSource = notifications;
        notifications.CollectionChanged += OnSourceChanged;
    }

    /// <summary>
    /// Appends a snapshot of the items, batching the update when the view owns the list.
    /// </summary>
    /// <param name="items">The items to append.</param>
    /// <exception cref="ArgumentNullException">The items are null.</exception>
    /// <exception cref="NotSupportedException">The source is read-only.</exception>
    /// <exception cref="ObjectDisposedException">The view has been disposed.</exception>
    protected void AddSourceRange(IEnumerable<T> items)
    {
        var source = SourceItems;
        if (_ownedSource != null)
        {
            _ownedSource.AddRange(items);
            return;
        }
        foreach (var item in items.CheckNotNull().ToArray())
        {
            source.Add(item);
        }
    }

    // A listener can dispose the view before its turn in the same notification.
    private void OnSourceChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (IsSourceAttached)
        {
            ApplySourceChange(args);
        }
    }

    /// <summary>
    /// Updates the visible list and selection in response to a source change.
    /// </summary>
    /// <param name="args">The change reported by the source collection.</param>
    protected virtual void ApplySourceChange(NotifyCollectionChangedEventArgs args) => ItemsChanged(args);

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
    int IList.IndexOf(object? value) => IndexOfListValue(Items, value);

    /// <summary>
    /// Finds an untyped list value, preferring the original item instance.
    /// </summary>
    /// <param name="items">The list to search.</param>
    /// <param name="value">The value to find.</param>
    /// <returns>The matching index, or -1 if no item matches.</returns>
    protected static int IndexOfListValue(IReadOnlyList<T> items, object? value) => value is T item ? FindPosition(items, item) :
        value is null && default(T) is null ? IndexOfItem(items, default) : -1;

    void ICollection.CopyTo(Array array, int index) =>
        (Items as ICollection ?? Items.ToArray()).CopyTo(array, index);

    /// <summary>
    /// Sets the initial selection before observers can subscribe to the view.
    /// </summary>
    /// <param name="items">The initial items in display order.</param>
    protected void InitializeSelection(IReadOnlyList<T> items)
    {
        _count = items.Count;
        _position = _count == 0 ? -1 : 0;
        _current = _position < 0 ? default : items[_position];
    }

    /// <summary>
    /// Publishes the visible change after reconciling item identity and position.
    /// </summary>
    /// <param name="args">The change to the visible collection.</param>
    protected void ItemsChanged(NotifyCollectionChangedEventArgs args)
    {
        var oldCount = _count;
        var oldPosition = _position;
        var oldItem = _current;
        _count = Count;
        var position = _position;
        if (position >= 0 && (position >= Count || !SameItem(Items[position], _current)))
        {
            var index = IndexOfItem(Items, _current);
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
                resync = _feedbackPosition.HasValue;
                _feedbackPosition = null;
                _feedbackItem = default;
            }
        }
        if (!wasPublishing)
        {
            NotifySelection(oldPosition, oldItem, resync);
        }
    }

    /// <summary>
    /// Raises a property change for bindings.
    /// </summary>
    /// <param name="name">The name of the property that changed.</param>
    protected virtual void OnPropertyChanged(string name) =>
        PropertyChanged?.Invoke(this, new(name));

    // Compares reference types by identity and value types by value.
    // The first item to compare.
    // The second item to compare.
    // True if both items represent the same selection.
    internal static bool SameItem(T? first, T? second) => typeof(T).IsValueType ? EqualityComparer<T>.Default.Equals(first!, second!) : ReferenceEquals(first, second);

    // Selection follows the same instance through inserts, moves, and refreshes.
    private static int IndexOfItem(IReadOnlyList<T> items, T? item)
    {
        for (var i = 0; i < items.Count; i++)
        {
            if (SameItem(items[i], item))
            {
                return i;
            }
        }
        return -1;
    }

    // Prefer the exact instance before accepting an equal value supplied by a caller.
    private static int FindPosition(IReadOnlyList<T> items, T item)
    {
        var position = IndexOfItem(items, item);
        if (position >= 0 || typeof(T).IsValueType)
        {
            return position;
        }
        for (var index = 0; index < items.Count; index++)
        {
            if (EqualityComparer<T>.Default.Equals(items[index], item))
            {
                return index;
            }
        }
        return -1;
    }

    // Two-way bindings read back their write while the selector is still resetting.
    // Echo that temporary selection until the control can accept the reconciled one.
    private void Select(int position)
    {
        if (_publishingItems)
        {
            if (position != _position || _feedbackPosition.HasValue)
            {
                _feedbackPosition = position;
                _feedbackItem = ItemAt(position);
            }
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
        _current = ItemAt(position);
    }

    // A negative position represents a cleared selection.
    private T? ItemAt(int position) => position >= 0 ? Items[position] : default;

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
