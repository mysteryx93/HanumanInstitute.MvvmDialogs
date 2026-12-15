namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Lets a navigation host animate a page change.
/// </summary>
public interface INavigationTransition
{
    /// <summary>
    /// Animates the page change. Call <see cref="NavigationTransitionContext.SwitchPage"/> once at the page switch.
    /// </summary>
    /// <param name="context">The page switch, direction and optional animation.</param>
    /// <param name="cancellationToken">Signals cancellation of the page change or its animation.</param>
    /// <returns>A task that completes after the transition.</returns>
    Task TransitionAsync(NavigationTransitionContext context, CancellationToken cancellationToken);
}
