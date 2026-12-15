using System.Collections.Generic;

namespace MvvmDialogs.Samples.Controls;

/// <summary>
/// Describes how a page appears in the Gallery breadcrumb.
/// </summary>
/// <param name="Title">The page title.</param>
/// <param name="Separator">The separator before this page, or null for the first page.</param>
/// <param name="IsCurrent">Whether this is the page on display.</param>
public record BreadcrumbItem(string Title, string? Separator, bool IsCurrent)
{
    /// <summary>
    /// Labels adjacent mail folders as siblings in the current history order.
    /// </summary>
    /// <param name="pages">The pages in one window's history, oldest first.</param>
    /// <returns>The items to display in the breadcrumb.</returns>
    public static IReadOnlyList<BreadcrumbItem> FromHistory(IReadOnlyList<INotifyPropertyChanged> pages)
    {
        var items = new BreadcrumbItem[pages.Count];
        for (var i = 0; i < items.Length; i++)
        {
            var page = pages[i];
            var separator = i == 0 ? null :
                pages[i - 1] is SiblingPageViewModel && page is SiblingPageViewModel ? "|" : ">";
            items[i] = new(IAppPage.TitleOf(page), separator, i == items.Length - 1);
        }
        return items;
    }
}
