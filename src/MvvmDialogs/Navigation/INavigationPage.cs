namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// A page presented by the navigation of one window.
/// </summary>
/// <typeparam name="TNavigation">The platform navigation.</typeparam>
public interface INavigationPage<TNavigation> : IView
    where TNavigation : class
{
    /// <summary>
    /// Gets or sets the navigation that presents the page. The dialog manager sets it when it registers the page.
    /// </summary>
    TNavigation Navigation { get; set; }
}
