namespace HanumanInstitute.MvvmDialogs.FrameworkDialogs;

// Handles ownership of storage items returned by pickers.
internal static class PickerResults
{
    // Returns the first selected item and disposes any additional selections.
    internal static T? TakeFirstAndDisposeRest<T>(IReadOnlyList<T>? items) where T : class, IDialogStorageItem
    {
        if (items == null || items.Count == 0)
        {
            return null;
        }
        for (var i = 1; i < items.Count; i++)
        {
            items[i].Dispose();
        }
        return items[0];
    }
}
