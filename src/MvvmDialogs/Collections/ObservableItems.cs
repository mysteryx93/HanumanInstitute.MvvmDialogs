using System.Collections.ObjectModel;
using System.Collections.Specialized;
using HanumanInstitute.MvvmDialogs.Private;

namespace HanumanInstitute.MvvmDialogs.Collections;

// Stores an owned list that can publish a batch of additions as one change.
// The item type.
// The initial items to copy into the list.
internal class ObservableItems<T>(IEnumerable<T> items) : ObservableCollection<T>(items)
{
    // Appends a snapshot of the new items and raises one collection notification.
    // The items to append.
    internal void AddRange(IEnumerable<T> items)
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
