namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// A collection with a bindable sorted or filtered display.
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
    /// Reevaluates the filter and comparer after an item property or external value changes.
    /// If a filter or comparer throws during a source change, correct it and call Refresh to reconcile the view.
    /// </summary>
    void Refresh();
}
