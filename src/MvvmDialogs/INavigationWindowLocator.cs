namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// A view locator that maps a navigation model to the custom window of each navigation window, separately from its layout view.
/// </summary>
public interface INavigationWindowLocator
{
    /// <summary>
    /// Locates the custom window of a navigation, such as NavigationManagerWindow.
    /// </summary>
    /// <param name="navigation">The navigation of the window.</param>
    /// <returns>The window definition, or null when none is mapped.</returns>
    ViewDefinition? LocateNavigationWindow(INavigationHistory navigation);
}
