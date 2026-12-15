namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Animates a page change on platform visuals.
/// Restore any properties changed by the animation before returning, including on cancellation.
/// </summary>
/// <typeparam name="TVisual">The visual supplied by the navigation host.</typeparam>
public interface INavigationPageTransition<in TVisual>
    where TVisual : class
{
    /// <summary>
    /// Animates the outgoing and incoming navigation visuals together on their UI thread.
    /// The host shows both visuals for the whole animation and keeps the incoming one on top when moving forward.
    /// </summary>
    /// <param name="from">The visual being left, or null when the host animates only the incoming visual.</param>
    /// <param name="to">The visual being shown, or null when the host animates only the outgoing visual.</param>
    /// <param name="forward">True for forward navigation, or false for Back.</param>
    /// <param name="cancellationToken">Cancels the animation.</param>
    /// <returns>A task that completes when the animation finishes.</returns>
    /// <exception cref="OperationCanceledException">The animation was canceled.</exception>
    Task AnimateAsync(TVisual? from, TVisual? to, bool forward, CancellationToken cancellationToken);
}
