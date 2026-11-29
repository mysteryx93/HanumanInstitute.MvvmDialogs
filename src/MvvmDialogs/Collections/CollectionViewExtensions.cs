namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// Moves selection within the visible list.
/// </summary>
public static class CollectionViewExtensions
{
    /// <summary>
    /// Selects the first visible item.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="view">The view whose selection changes.</param>
    public static void MoveCurrentToFirst<T>(this ICollectionView<T> view) => view.CurrentPosition = 0;

    /// <summary>
    /// Selects the last visible item.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="view">The view whose selection changes.</param>
    public static void MoveCurrentToLast<T>(this ICollectionView<T> view) => view.CurrentPosition = view.Count - 1;
}
