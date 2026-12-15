namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Describes a page change and lets a presenter choose when to switch pages.
/// </summary>
public class NavigationTransitionContext
{
    private readonly Func<bool> _switchPage;
    private readonly Func<object?> _getPageAnimation;

    /// <summary>
    /// Creates the context for a presenter to animate a page change.
    /// </summary>
    /// <param name="switchPage">Applies the page change and returns whether it took effect.</param>
    /// <param name="isForward">True when opening a page, or false when returning to a previous page.</param>
    /// <param name="getPageAnimation">Reads the page's declared animation, or null for the host default.</param>
    /// <exception cref="ArgumentNullException">A callback is null.</exception>
    public NavigationTransitionContext(Func<bool> switchPage, bool isForward, Func<object?> getPageAnimation)
    {
        _switchPage = switchPage ?? throw new ArgumentNullException(nameof(switchPage));
        IsForward = isForward;
        _getPageAnimation = getPageAnimation ?? throw new ArgumentNullException(nameof(getPageAnimation));
    }

    /// <summary>
    /// Gets whether the change opens a page. Back plays the closing page's animation in reverse.
    /// </summary>
    public bool IsForward { get; }

    /// <summary>
    /// Gets the declared animation, or null for the host default. Read it after <see cref="SwitchPage"/>.
    /// Forward uses the incoming view's animation. Back uses the oldest closing page's animation.
    /// </summary>
    public object? PageAnimation => _getPageAnimation();

    /// <summary>
    /// Applies the page change. Call once when the host should switch pages.
    /// </summary>
    /// <returns>True when the navigation request took effect.</returns>
    public bool SwitchPage() => _switchPage();
}
