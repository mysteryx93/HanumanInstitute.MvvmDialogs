namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Displays the current page selected by the navigation stack.
/// </summary>
public interface INavigationSurface<TView>
    where TView : class
{
    /// <summary>
    /// Gets or displays the current view in this host.
    /// </summary>
    TView? CurrentView { get; set; }
}
