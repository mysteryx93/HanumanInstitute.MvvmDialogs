namespace MvvmDialogs.Samples.Quickstart.Views;

/// <summary>
/// The window that hosts the Quickstart pages, with its title and startup size. Composition maps NavigationManager to it.
/// </summary>
public class NavigationManagerWindow : Window
{
    /// <summary>
    /// Sets the window's title and startup size.
    /// </summary>
    public NavigationManagerWindow()
    {
        Title = "MvvmDialogs Quickstart";
        this.ResizeOnActivation(400, 300);
    }
}
