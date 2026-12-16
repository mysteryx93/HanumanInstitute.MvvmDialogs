namespace HanumanInstitute.MvvmDialogs.WinUI.Navigation;

/// <summary>
/// Navigation settings that a page view declares for itself.
/// </summary>
public static class PageNavigation
{
    /// <summary>
    /// The animation that opens the page and, played backward, closes it.
    /// Null uses the window's transition. Set NullTransition to change pages without animation.
    /// </summary>
    public static readonly DependencyProperty TransitionProperty = DependencyProperty.RegisterAttached(
        "Transition", typeof(object), typeof(PageNavigation), new PropertyMetadata(null));

    /// <summary>
    /// How the page retains its view while inactive in history. Null uses the dialog manager's DefaultViewCacheMode.
    /// </summary>
    public static readonly DependencyProperty ViewCacheModeProperty = DependencyProperty.RegisterAttached(
        "ViewCacheMode", typeof(object), typeof(PageNavigation), new PropertyMetadata(null));

    /// <summary>
    /// Gets the page's animation.
    /// </summary>
    /// <param name="view">The page view.</param>
    /// <returns>The animation, or null to use the window's.</returns>
    public static INavigationPageTransition<FrameworkElement>? GetTransition(FrameworkElement view) =>
        view.GetValue(TransitionProperty) as INavigationPageTransition<FrameworkElement>;

    /// <summary>
    /// Sets the page's animation.
    /// </summary>
    /// <param name="view">The page view.</param>
    /// <param name="value">The animation, or null to use the window's.</param>
    public static void SetTransition(FrameworkElement view, INavigationPageTransition<FrameworkElement>? value) =>
        view.SetValue(TransitionProperty, value);

    /// <summary>
    /// Gets the page's cache mode.
    /// </summary>
    /// <param name="view">The page view.</param>
    /// <returns>The cache mode, or null to use the dialog manager's default.</returns>
    public static NavigationViewCacheMode? GetViewCacheMode(FrameworkElement view) => view.GetValue(ViewCacheModeProperty) as NavigationViewCacheMode?;

    /// <summary>
    /// Sets the page's cache mode.
    /// </summary>
    /// <param name="view">The page view.</param>
    /// <param name="value">The cache mode, or null to use the dialog manager's default.</param>
    public static void SetViewCacheMode(FrameworkElement view, NavigationViewCacheMode? value) => view.SetValue(ViewCacheModeProperty, value);
}
