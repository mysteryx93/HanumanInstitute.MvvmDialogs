using System.Collections.Generic;
using Avalonia.Data.Converters;
using MvvmDialogs.Samples.Controls;

namespace AvaloniaGallery.Controls;

/// <summary>
/// Projects navigation history into items for the breadcrumb.
/// </summary>
public static class NavigationBreadcrumb
{
    /// <summary>
    /// Converts the history to display items in navigation order.
    /// </summary>
    public static FuncValueConverter<IReadOnlyList<INotifyPropertyChanged>, IReadOnlyList<BreadcrumbItem>> Items { get; } =
        new(pages => pages is null ? [] : BreadcrumbItem.FromHistory(pages));
}
