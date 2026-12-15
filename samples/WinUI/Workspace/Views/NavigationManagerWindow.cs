namespace MvvmDialogs.Samples.Workspace;

/// <summary>
/// The window that hosts the workspace pages, with its title and startup size. ViewLocator maps NavigationManager to it.
/// </summary>
public class NavigationManagerWindow : Window
{
    /// <summary>
    /// Sets the window's title and startup size.
    /// </summary>
    public NavigationManagerWindow()
    {
        Title = "Workspace demo";
        this.ResizeOnActivation(1100, 700);
    }
}
