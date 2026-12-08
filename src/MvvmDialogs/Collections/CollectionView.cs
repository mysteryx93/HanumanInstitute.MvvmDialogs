using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// An observable list with current-item selection.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
public class CollectionView<T> : CollectionViewBase<T>, IList<T>, IList
{
    /// <summary>
    /// Creates an empty collection.
    /// </summary>
    public CollectionView()
        : this(Array.Empty<T>())
    {
    }

    /// <summary>
    /// Creates an editable collection initialized with the supplied items.
    /// </summary>
    /// <param name="items">The initial items to copy into the collection.</param>
    public CollectionView(IEnumerable<T> items)
    {
        var source = new ObservableItems<T>(items);
        ObserveOwnedSource(source, source);
    }

    /// <summary>
    /// Creates a collection view that follows the source or owns a copy.
    /// </summary>
    /// <param name="source">The source collection.</param>
    /// <param name="follow">True to follow the source. False copies its items.</param>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    protected CollectionView(ObservableCollection<T> source, bool follow)
    {
        source.CheckNotNull();
        if (follow)
        {
            ObserveSource(source, source, writableSource: source);
        }
        else
        {
            var owned = new ObservableItems<T>(source);
            ObserveOwnedSource(owned, owned);
        }
    }

    /// <summary>
    /// Follows a read-only source for display and selection.
    /// </summary>
    /// <param name="source">The source items.</param>
    /// <param name="notifications">The collection change notifications for those items.</param>
    protected CollectionView(IReadOnlyList<T> source, INotifyCollectionChanged notifications) => ObserveSource(source, notifications);

    /// <summary>
    /// Follows a writable source and applies edits to it.
    /// Call Dispose() when you finish using the view to unsubscribe from the source.
    /// </summary>
    /// <param name="source">The collection to follow on the view's thread.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
    public static CollectionView<T> From(ObservableCollection<T> source) => new(source, follow: true);

    /// <summary>
    /// Follows a read-only source. Edit the source through its owner.
    /// Call Dispose() when you finish using the view to unsubscribe from the source.
    /// </summary>
    /// <param name="source">The collection to follow on the view's thread.</param>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    public static CollectionView<T> From(ReadOnlyObservableCollection<T> source) => new(source.CheckNotNull(), source);

    /// <summary>
    /// Gets the source items in collection order.
    /// </summary>
    public IReadOnlyList<T> Source => SourceInOrder;

    /// <inheritdoc />
    protected override IReadOnlyList<T> Items => SourceInOrder;

    /// <summary>
    /// Gets or replaces an item at the given position.
    /// </summary>
    /// <param name="index">The zero-based position of the item.</param>
    public new T this[int index]
    {
        get => Source[index];
        set => SourceItems[index] = value;
    }

    /// <inheritdoc />
    public void Add(T item) => SourceItems.Add(item);

    /// <summary>
    /// Appends a snapshot of the supplied items.
    /// </summary>
    /// <param name="items">The items to append.</param>
    public void AddRange(IEnumerable<T> items) => AddSourceRange(items);

    /// <inheritdoc />
    public void Clear() => SourceItems.Clear();
    /// <inheritdoc />
    public bool Contains(T item) => Source.Contains(item);
    /// <inheritdoc />
    public void CopyTo(T[] array, int arrayIndex) => (Source as ICollection<T> ?? Source.ToArray()).CopyTo(array, arrayIndex);
    /// <inheritdoc />
    public int IndexOf(T item) => (Source as IList<T>)?.IndexOf(item) ?? Array.IndexOf(Source.ToArray(), item);
    /// <inheritdoc />
    public void Insert(int index, T item) => SourceItems.Insert(index, item);
    /// <inheritdoc />
    public bool Remove(T item) => SourceItems.Remove(item);
    /// <inheritdoc />
    public void RemoveAt(int index) => SourceItems.RemoveAt(index);
    /// <inheritdoc />
    public bool IsReadOnly => !CanEditSource;

    bool IList.IsReadOnly => IsReadOnly;
    bool IList.IsFixedSize => IsReadOnly;
    object? IList.this[int index] { get => Source[index]; set => ((IList)SourceItems)[index] = value; }
    int IList.IndexOf(object? value) => IndexOfListValue(SourceInOrder, value);
    int IList.Add(object? value) => ((IList)SourceItems).Add(value);
    void IList.Clear() => Clear();
    void IList.Insert(int index, object? value) => ((IList)SourceItems).Insert(index, value);

    void IList.Remove(object? value)
    {
        var source = SourceItems;
        var index = IndexOfListValue(source, value);
        if (index >= 0)
        {
            source.RemoveAt(index);
        }
    }

    void IList.RemoveAt(int index) => RemoveAt(index);

    /// <summary>
    /// Moves an item while preserving the selected instance.
    /// </summary>
    /// <param name="oldIndex">The item's current position.</param>
    /// <param name="newIndex">The item's destination position.</param>
    /// <exception cref="ArgumentOutOfRangeException">Either index is outside the list.</exception>
    /// <exception cref="NotSupportedException">The source is read-only.</exception>
    public void Move(int oldIndex, int newIndex)
    {
        var source = SourceItems;
        if ((uint)newIndex >= (uint)source.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(newIndex));
        }
        source.Move(oldIndex, newIndex);
    }
}
