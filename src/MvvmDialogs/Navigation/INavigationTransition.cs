namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Animates a navigation surface's page change.
/// The surface calls the commit callback once at the visual handoff.
/// </summary>
public interface INavigationTransition
{
    /// <summary>
    /// Plays the transition around the page change.
    /// </summary>
    /// <param name="commit">Presents the destination and returns whether it became current.</param>
    /// <param name="forward">True when opening a page, or false when returning to a previous page.</param>
    /// <param name="cancellationToken">Cancels the transition before the handoff.</param>
    /// <returns>A task that completes after the transition.</returns>
    Task TransitionAsync(Func<bool> commit, bool forward, CancellationToken cancellationToken);
}
