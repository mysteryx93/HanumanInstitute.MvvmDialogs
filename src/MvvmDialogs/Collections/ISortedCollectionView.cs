namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// An owned collection with a bindable sorted or filtered display.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
public interface ISortedCollectionView<T> : ICollectionView<T>
{
    /// <summary>
    /// Gets a read-only list of all items in source order, including filtered-out items.
    /// </summary>
    IReadOnlyList<T> Source { get; }

    /// <summary>
    /// Gets or sets the inclusion predicate. Null includes all items.
    /// </summary>
    Predicate<T>? Filter { get; set; }

    /// <summary>
    /// Gets or sets the display order. Null preserves source order.
    /// </summary>
    IComparer<T>? Comparer { get; set; }

    /// <summary>
    /// Moves an item within <see cref="Source"/> while keeping the filter and comparer active.
    /// Items that compare equal follow their new source order.
    /// </summary>
    /// <param name="oldIndex">The item's current index in the source.</param>
    /// <param name="newIndex">The item's final index in the source.</param>
    /// <exception cref="ArgumentOutOfRangeException">Either index is outside the source.</exception>
    void Move(int oldIndex, int newIndex);

    /// <summary>
    /// Reevaluates the filter and comparer after an item property or external value changes.
    /// </summary>
    void Refresh();
}
