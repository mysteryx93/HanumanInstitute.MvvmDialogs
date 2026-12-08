using System.Collections.ObjectModel;

namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// An editable observable list with current-item selection.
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

    // Observes and edits the supplied list.
    private protected CollectionView(ObservableCollection<T> source) => ObserveSource(source, source, writableSource: source);

    /// <summary>
    /// Follows a writable source and applies edits to it.
    /// Call Dispose() when you finish using the view to unsubscribe from the source.
    /// </summary>
    /// <param name="source">The collection to follow on the view's thread.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
    public static CollectionView<T> From(ObservableCollection<T> source) => new(source.CheckNotNull());

    /// <summary>
    /// Gets the editable source, including its collection notifications.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The view has been disposed.</exception>
    public ObservableCollection<T> Source => SourceItems;

    /// <inheritdoc />
    protected override IReadOnlyList<T> Items => SourceInOrder;

    /// <summary>
    /// Gets or replaces an item at the given position.
    /// </summary>
    /// <param name="index">The zero-based position of the item.</param>
    public new T this[int index]
    {
        get => Source[index];
        set => Source[index] = value;
    }

    /// <inheritdoc />
    public void Add(T item) => Source.Add(item);

    /// <summary>
    /// Appends a snapshot of the supplied items.
    /// </summary>
    /// <param name="items">The items to append.</param>
    public void AddRange(IEnumerable<T> items) => AddSourceRange(items);

    /// <inheritdoc />
    public void Clear() => Source.Clear();
    /// <inheritdoc />
    public bool Contains(T item) => Source.Contains(item);
    /// <inheritdoc />
    public void CopyTo(T[] array, int arrayIndex) => Source.CopyTo(array, arrayIndex);
    /// <inheritdoc />
    public int IndexOf(T item) => Source.IndexOf(item);
    /// <inheritdoc />
    public void Insert(int index, T item) => Source.Insert(index, item);
    /// <inheritdoc />
    public bool Remove(T item) => Source.Remove(item);
    /// <inheritdoc />
    public void RemoveAt(int index) => Source.RemoveAt(index);
    /// <inheritdoc />
    public bool IsReadOnly => false;

    bool IList.IsReadOnly => false;
    bool IList.IsFixedSize => false;
    object? IList.this[int index] { get => Source[index]; set => ((IList)Source)[index] = value; }
    int IList.IndexOf(object? value) => IndexOfListValue(SourceInOrder, value);
    int IList.Add(object? value) => ((IList)Source).Add(value);
    void IList.Clear() => Clear();
    void IList.Insert(int index, object? value) => ((IList)Source).Insert(index, value);

    void IList.Remove(object? value)
    {
        var source = Source;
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
    public void Move(int oldIndex, int newIndex)
    {
        if ((uint)newIndex >= (uint)Source.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(newIndex));
        }
        Source.Move(oldIndex, newIndex);
    }
}
