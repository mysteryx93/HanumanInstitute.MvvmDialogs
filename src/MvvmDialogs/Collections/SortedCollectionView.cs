namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// Owns an editable list and presents its items in sorted or filtered order.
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
    /// Adds an item and updates the visible list.
    /// </summary>
    /// <param name="item">The item to append to the source.</param>
    public void Add(T item) => SourceItems.Add(item);

    /// <summary>
    /// Adds the supplied items with one collection update.
    /// </summary>
    /// <param name="items">The items to append to the source.</param>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> is null.</exception>
    public override void AddRange(IEnumerable<T> items) => SourceItems.AddRange(items);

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
