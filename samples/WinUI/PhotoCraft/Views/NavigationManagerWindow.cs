namespace MvvmDialogs.Samples.PhotoCraft.Views;

/// <summary>
/// The window that hosts the PhotoCraft pages, with its title and startup size. The generated locator finds it by its name.
/// </summary>
public class NavigationManagerWindow : Window
{
    /// <summary>
    /// Sets the window's title and startup size.
    /// </summary>
    public NavigationManagerWindow()
    {
        Title = "PhotoCraft demo";
        this.ResizeOnActivation(760, 500);
    }
}
