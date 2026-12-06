using System.Collections.Specialized;

namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// A bindable list with a typed current item. A position of -1 clears selection.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
public interface ICollectionView<T> : IReadOnlyList<T>, INotifyCollectionChanged, INotifyPropertyChanged
{
    /// <summary>
    /// Gets or selects an item in the visible list.
    /// </summary>
    T? CurrentItem { get; set; }

    /// <summary>
    /// Gets or selects a zero-based position in the visible list.
    /// </summary>
    int CurrentPosition { get; set; }

}
