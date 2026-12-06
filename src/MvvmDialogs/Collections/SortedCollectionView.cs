namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// Presents a list in sorted or filtered order.
/// The view owns an editable copy of its initial items.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
public class SortedCollectionView<T> : SortedCollectionViewBase<T>
{
    /// <summary>
    /// Creates an empty collection.
    /// </summary>
    public SortedCollectionView()
        : this(Array.Empty<T>())
    {
    }

    /// <summary>
    /// Copies the supplied items into the owned collection.
    /// </summary>
    /// <param name="items">The initial items in source order.</param>
    public SortedCollectionView(IEnumerable<T> items)
        : base(items)
    {
    }

    /// <summary>
    /// Gets the owned items in source order.
    /// </summary>
    protected new System.Collections.ObjectModel.ObservableCollection<T> SourceItems => base.SourceItems;

    /// <summary>
    /// Adds an item and updates the visible list.
    /// </summary>
    /// <param name="item">The item to append to the source.</param>
    public void Add(T item) => SourceItems.Add(item);

    /// <summary>
    /// Adds the supplied items with one collection update.
    /// </summary>
    /// <param name="items">The items to append to the source.</param>
    public void AddRange(IEnumerable<T> items) => AddSourceRange(items);

    /// <summary>
    /// Moves an item in source order while retaining the filter and comparer.
    /// </summary>
    /// <param name="oldIndex">The item's current source index.</param>
    /// <param name="newIndex">The item's final source index.</param>
    /// <exception cref="ArgumentOutOfRangeException">Either index is outside the source.</exception>
    public void Move(int oldIndex, int newIndex) => MoveSource(oldIndex, newIndex);

    /// <summary>
    /// Removes the first matching item from the owned collection, even if it is filtered out.
    /// </summary>
    /// <param name="item">The item to remove.</param>
    /// <returns>True if the item was removed.</returns>
    public bool Remove(T item) => SourceItems.Remove(item);

    /// <summary>
    /// Removes all items and clears the selection.
    /// </summary>
    public void Clear() => SourceItems.Clear();
}
