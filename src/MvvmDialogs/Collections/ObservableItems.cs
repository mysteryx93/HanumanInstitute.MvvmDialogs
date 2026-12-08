using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// An observable collection that can append a batch of items as a single reset.
/// </summary>
/// <typeparam name="T">The item type.</typeparam>
/// <param name="items">The initial items to copy into the collection.</param>
public class ObservableItems<T>(IEnumerable<T> items) : ObservableCollection<T>(items)
{
    /// <summary>
    /// Appends a snapshot of the items in enumeration order.
    /// A nonempty batch raises one collection reset notification.
    /// </summary>
    /// <param name="items">The items to append.</param>
    /// <exception cref="ArgumentNullException">The items are null.</exception>
    /// <exception cref="InvalidOperationException">The collection rejects a reentrant edit during notification.</exception>
    public void AddRange(IEnumerable<T> items)
    {
        var additions = items.CheckNotNull().ToArray();
        if (additions.Length == 0)
        {
            return;
        }
        CheckReentrancy();
        foreach (var item in additions)
        {
            Items.Add(item);
        }
        OnPropertyChanged(new(nameof(Count)));
        OnPropertyChanged(new("Item[]"));
        OnCollectionChanged(new(NotifyCollectionChangedAction.Reset));
    }
}
