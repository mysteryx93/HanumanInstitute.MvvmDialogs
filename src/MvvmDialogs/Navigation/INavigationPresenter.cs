namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Displays a navigation's pages and animates the changes between them.
/// </summary>
/// <typeparam name="TTransition">The platform page animation.</typeparam>
public interface INavigationPresenter<TTransition> : INavigationTransition
    where TTransition : class
{
    /// <summary>
    /// Gets or sets the host transition override. Null uses the dialog manager's default when attached.
    /// </summary>
    TTransition? PageTransition { get; set; }

    /// <summary>
    /// Shows a page. The navigation calls it when the page on display changes, and when the presenter attaches.
    /// </summary>
    /// <param name="view">The page to show, or null to show none.</param>
    void Display(object? view);
}
