namespace HanumanInstitute.MvvmDialogs.Avalonia.Navigation;

/// <summary>
/// Exposes the page presenter in a custom navigation layout.
/// </summary>
public interface INavigationHost
{
    /// <summary>
    /// Gets the presenter that displays the navigation pages.
    /// </summary>
    NavigationPresenter NavigationPresenter { get; }
}
