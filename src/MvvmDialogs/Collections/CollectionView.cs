using System.Collections.ObjectModel;

namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// An editable observable list with current-item selection.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
public class CollectionView<T> : CollectionViewBase<T>, IList<T>, IList
{
    private readonly ObservableItems<T> _source;

    /// <summary>
    /// Creates an empty collection.
    /// </summary>
    public CollectionView()
        : this([])
    {
    }

    /// <summary>
    /// Creates an editable collection initialized with the supplied items.
    /// </summary>
    /// <param name="items">The initial items to copy into the collection.</param>
    public CollectionView(IEnumerable<T> items)
    {
        _source = new(items);
        _source.CollectionChanged += (_, args) => ItemsChanged(args);
        InitializeSelection(_source);
    }

    /// <summary>
    /// Gets the editable source, including its collection notifications.
    /// </summary>
    public ObservableCollection<T> Source => _source;

        protected override IReadOnlyList<T> Items => Source;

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
    /// Adds the supplied items with one collection notification.
    /// </summary>
    /// <param name="items">The items to append.</param>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> is null.</exception>
    public override void AddRange(IEnumerable<T> items) => _source.AddRange(items);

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
    int IList.Add(object? value) => ((IList)Source).Add(value);
    void IList.Clear() => Clear();
    void IList.Insert(int index, object? value) => ((IList)Source).Insert(index, value);
    void IList.Remove(object? value) => ((IList)Source).Remove(value);
    void IList.RemoveAt(int index) => RemoveAt(index);

    /// <summary>
    /// Moves an item while preserving the selected instance.
    /// </summary>
    /// <param name="oldIndex">The item's current position.</param>
    /// <param name="newIndex">The item's destination position.</param>
    /// <exception cref="ArgumentOutOfRangeException">Either index is outside the list.</exception>
    public void Move(int oldIndex, int newIndex)
    {
        if ((uint)newIndex >= (uint)Count)
        {
            throw new ArgumentOutOfRangeException(nameof(newIndex));
        }
        Source.Move(oldIndex, newIndex);
    }
}
