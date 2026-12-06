using System.Collections.ObjectModel;

namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// Presents a sorted or filtered view of a collection owned elsewhere.
/// Dispose the view when it no longer needs to follow the source.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
public class FollowingSortedCollectionView<T> : SortedCollectionViewBase<T>, IDisposable
{
    /// <summary>
    /// Follows the supplied collection without copying it.
    /// </summary>
    /// <param name="source">The collection to follow.</param>
    public FollowingSortedCollectionView(ReadOnlyObservableCollection<T> source) : base(source)
    {
    }
    /// <summary>
    /// Stops following the source and retains a snapshot.
    /// </summary>
    public void Dispose() => StopFollowing();
}
