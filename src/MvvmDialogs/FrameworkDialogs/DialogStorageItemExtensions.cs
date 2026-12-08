namespace HanumanInstitute.MvvmDialogs.FrameworkDialogs;

/// <summary>
/// Handles ownership of storage items returned by pickers.
/// </summary>
public static class DialogStorageItemExtensions
{
    /// <summary>
    /// Keeps the first selected item and disposes the remaining items in order.
    /// If disposal fails, the exception propagates and the caller retains responsibility for the items left open.
    /// </summary>
    /// <typeparam name="T">The storage item type.</typeparam>
    /// <param name="items">The selected items. Null represents an empty selection.</param>
    /// <returns>The first item, or null if the selection is empty.</returns>
    public static T? TakeFirstAndDisposeRest<T>(this IReadOnlyList<T>? items)
        where T : class, IDialogStorageItem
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
