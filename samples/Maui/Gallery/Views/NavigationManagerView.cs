using HanumanInstitute.MvvmDialogs.Maui.Navigation;
using MauiGallery.Controls;

namespace MauiGallery.Views;

/// <summary>
/// The navigation layout of each gallery window: Back in the upper-right corner, and the history below the pages.
/// The generated locator finds it by its name. Its binding context is the window's NavigationManager.
/// </summary>
public partial class NavigationManagerView : Grid
{
    /// <summary>
    /// Builds the layout around the page presenter.
    /// </summary>
    public NavigationManagerView()
    {
        RowDefinitions.Add(new RowDefinition(GridLength.Star));
        RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        // Overlays the page's upper-right corner.
        var back = new BackToButton
        {
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Start,
            Margin = new(12, 8)
        };
        back.SetBinding(BackToButton.NavigationHistoryProperty, new Binding("."));
        back.SetBinding(IsEnabledProperty, new Binding(nameof(INavigationHistory.CanGoBack)));
        // Shows the history in navigation order.
        var breadcrumb = new NavigationBreadcrumb
        {
            Margin = new(24, 6, 24, 8)
        };
        breadcrumb.SetBinding(NavigationBreadcrumb.NavigationHistoryProperty, new Binding("."));
        Add(new NavigationPresenter());
        Add(back);
        SetRow((BindableObject)breadcrumb, 1);
        Add(breadcrumb);
    }
}
