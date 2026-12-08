using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// Presents a list in sorted or filtered order.
/// Construct it to own a copy, or use <see cref="From(ObservableCollection{T})"/> to follow a source.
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

    // Follows the source selected by either factory overload.
    private SortedCollectionView(IReadOnlyList<T> source, INotifyCollectionChanged notifications, ObservableCollection<T>? writableSource = null)
        : base(source, notifications, writableSource) { }

    /// <summary>
    /// Follows a writable source and applies edits to it.
    /// Call Dispose() when you finish using the view to unsubscribe from the source.
    /// </summary>
    /// <param name="source">The collection to follow on the view's thread.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
    public static SortedCollectionView<T> From(ObservableCollection<T> source) =>
        new(new ReadOnlyCollection<T>(source.CheckNotNull()), source, writableSource: source);

    /// <summary>
    /// Follows a read-only source. Edit the source through its owner.
    /// Call Dispose() when you finish using the view to unsubscribe from the source.
    /// </summary>
    /// <param name="source">The collection to follow on the view's thread.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
    public static SortedCollectionView<T> From(ReadOnlyObservableCollection<T> source) =>
        new(source.CheckNotNull(), source);

    /// <summary>
    /// Adds an item and updates the visible list.
    /// </summary>
    /// <param name="item">The item to append to the source.</param>
    /// <exception cref="NotSupportedException">The source is read-only.</exception>
    /// <exception cref="ObjectDisposedException">The view has been disposed.</exception>
    public void Add(T item) => SourceItems.Add(item);

    /// <summary>
    /// Adds the supplied items. An owned source publishes one collection update.
    /// </summary>
    /// <param name="items">The items to append to the source.</param>
    /// <exception cref="ArgumentNullException"><paramref name="items"/> is null.</exception>
    /// <exception cref="NotSupportedException">The source is read-only.</exception>
    /// <exception cref="ObjectDisposedException">The view has been disposed.</exception>
    public void AddRange(IEnumerable<T> items) => AddSourceRange(items);

    /// <summary>
    /// Moves an item in source order while retaining the filter and comparer.
    /// </summary>
    /// <param name="oldIndex">The item's current source index.</param>
    /// <param name="newIndex">The item's final source index.</param>
    /// <exception cref="ArgumentOutOfRangeException">Either index is outside the source.</exception>
    /// <exception cref="NotSupportedException">The source is read-only.</exception>
    /// <exception cref="ObjectDisposedException">The view has been disposed.</exception>
    public void Move(int oldIndex, int newIndex) => MoveSource(oldIndex, newIndex);

    /// <summary>
    /// Removes the first matching item from the writable source, even if it is filtered out.
    /// </summary>
    /// <param name="item">The item to remove.</param>
    /// <returns>True if the item was removed.</returns>
    /// <exception cref="NotSupportedException">The source is read-only.</exception>
    /// <exception cref="ObjectDisposedException">The view has been disposed.</exception>
    public bool Remove(T item) => SourceItems.Remove(item);

    /// <summary>
    /// Removes all items and clears the selection.
    /// </summary>
    /// <exception cref="NotSupportedException">The source is read-only.</exception>
    /// <exception cref="ObjectDisposedException">The view has been disposed.</exception>
    public void Clear() => SourceItems.Clear();
}
