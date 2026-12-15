namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Lets the dialog manager await presentation of a registered navigation page.
/// </summary>
public interface INavigationPresentation
{
    /// <summary>
    /// Shows the page and waits for the host's transition to finish.
    /// Closing the source before the page is shown cancels the request.
    /// </summary>
    /// <param name="source">The view that requested the page, or null.</param>
    /// <param name="history">How the page changes Back history.</param>
    /// <param name="token">Cancels the request before the handoff.</param>
    /// <returns>A task that completes after presentation.</returns>
    Task ShowAsync(IView? source, NavigationAction history, CancellationToken token);
}
