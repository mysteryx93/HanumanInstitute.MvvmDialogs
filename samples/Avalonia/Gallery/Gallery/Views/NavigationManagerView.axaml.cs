namespace AvaloniaGallery.Views;

/// <summary>
/// The navigation layout of each gallery window: Back in the upper-right corner, and the history below the pages.
/// The generated locator finds it by its name. Its data context is the window's NavigationManager.
/// </summary>
public partial class NavigationManagerView : UserControl
{
    public NavigationManagerView() => InitializeComponent();
}
