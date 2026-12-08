namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// Presents open ViewModels with selection, manual ordering, and vetoable closure.
/// </summary>
/// <typeparam name="T">The ViewModel type.</typeparam>
/// <remarks>Perform workspace operations on the host's UI thread.</remarks>
public interface IWorkspaceCollectionView<T> : ISortedCollectionView<T>
    where T : class, INotifyPropertyChanged
{
    /// <summary>
    /// Adds the ViewModel and calls <see cref="IViewLoaded.OnLoaded"/> even if the item is filtered out.
    /// The first visible item is selected when the view becomes nonempty. Adding an existing instance has no effect.
    /// </summary>
    /// <param name="item">The ViewModel to add.</param>
    void Add(T item);

    /// <summary>
    /// Appends a snapshot of the supplied ViewModels.
    /// </summary>
    /// <param name="items">The ViewModels to append.</param>
    void AddRange(IEnumerable<T> items);

    /// <summary>
    /// Moves an item in source order while retaining the filter and comparer.
    /// </summary>
    /// <param name="oldIndex">The item's current source index.</param>
    /// <param name="newIndex">The item's final source index.</param>
    /// <exception cref="ArgumentOutOfRangeException">Either index is outside the source.</exception>
    void Move(int oldIndex, int newIndex);

    /// <summary>
    /// Requests a close decision for one open item.
    /// </summary>
    /// <param name="item">The ViewModel whose opening should close.</param>
    /// <returns>True if the opening closed, or false on veto or when the item was absent.</returns>
    Task<bool> RequestCloseAsync(T item);

    /// <summary>
    /// Requests closure in manual order, including filtered-out items.
    /// </summary>
    /// <returns>True if the workspace is empty after the request.</returns>
    Task<bool> RequestCloseAllAsync();
}
