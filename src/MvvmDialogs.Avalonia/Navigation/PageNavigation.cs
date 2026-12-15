using Avalonia.Animation;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Navigation;

/// <summary>
/// Navigation settings that a page view declares for itself.
/// </summary>
public static class PageNavigation
{
    /// <summary>
    /// The animation that opens the page and, played backward, closes it.
    /// Null uses the presenter's PageTransition. Set NullTransition to change pages without animation.
    /// </summary>
    public static readonly AttachedProperty<IPageTransition?> TransitionProperty =
        AvaloniaProperty.RegisterAttached<Control, IPageTransition?>("Transition", typeof(PageNavigation));

    /// <summary>
    /// How the page retains its view while inactive in history. Unset uses the host's default.
    /// </summary>
    public static readonly AttachedProperty<NavigationCacheMode?> CacheModeProperty =
        AvaloniaProperty.RegisterAttached<Control, NavigationCacheMode?>("CacheMode", typeof(PageNavigation));

    /// <summary>
    /// Gets the page's animation.
    /// </summary>
    /// <param name="view">The page view.</param>
    /// <returns>The animation, or null to use the presenter's.</returns>
    public static IPageTransition? GetTransition(Control view) => view.GetValue(TransitionProperty);

    /// <summary>
    /// Sets the page's animation.
    /// </summary>
    /// <param name="view">The page view.</param>
    /// <param name="value">The animation, or null to use the presenter's.</param>
    public static void SetTransition(Control view, IPageTransition? value) => view.SetValue(TransitionProperty, value);

    /// <summary>
    /// Gets the page's cache mode.
    /// </summary>
    /// <param name="view">The page view.</param>
    /// <returns>The cache mode, or null to use the host's default.</returns>
    public static NavigationCacheMode? GetCacheMode(Control view) => view.GetValue(CacheModeProperty);

    /// <summary>
    /// Sets the page's cache mode.
    /// </summary>
    /// <param name="view">The page view.</param>
    /// <param name="value">The cache mode, or null to use the host's default.</param>
    public static void SetCacheMode(Control view, NavigationCacheMode? value) => view.SetValue(CacheModeProperty, value);
}
