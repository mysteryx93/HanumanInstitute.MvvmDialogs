namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Presents a registered navigation page through its host's stack.
/// </summary>
public interface INavigationPresentation
{
    /// <summary>
    /// Shows the page without a transition.
    /// </summary>
    /// <param name="options">The resolved navigation options.</param>
    void Show(ShowOptions options);

    /// <summary>
    /// Shows the page during the host's transition and waits for presentation.
    /// Closing the source before the handoff cancels the request.
    /// </summary>
    /// <param name="source">The view that requested the page, or null.</param>
    /// <param name="options">The resolved navigation options.</param>
    /// <param name="token">Cancels the request before the handoff.</param>
    /// <returns>A task that completes after presentation.</returns>
    Task ShowAsync(IView? source, ShowOptions options, CancellationToken token);
}
