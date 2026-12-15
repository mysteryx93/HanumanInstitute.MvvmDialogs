namespace MvvmDialogs.Samples.Views;

/// <summary>
/// The window that hosts the gallery pages, with its title and startup size. The generated locator finds it by its name.
/// </summary>
public class NavigationManagerWindow : Window
{
    /// <summary>
    /// Sets the window's title and startup size.
    /// </summary>
    public NavigationManagerWindow()
    {
        Title = "MvvmDialogs Gallery";
        this.ResizeOnActivation(680, 520);
    }
}
