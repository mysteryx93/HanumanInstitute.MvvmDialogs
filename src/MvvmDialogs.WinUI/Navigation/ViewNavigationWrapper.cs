using Microsoft.UI.Xaml.Controls;

namespace HanumanInstitute.MvvmDialogs.WinUI.Navigation;

/// <summary>
/// Wraps a WinUI view as a page in a window's navigation.
/// </summary>
public class ViewNavigationWrapper : NavigationPageBase<ViewNavigationWrapper, FrameworkElement, NavigationManager>
{
    /// <summary>
    /// Initializes a new instance of the ViewNavigationWrapper class.
    /// </summary>
    /// <param name="navigationManager">The navigation that presents the page.</param>
    public ViewNavigationWrapper(NavigationManager navigationManager) : base(navigationManager)
    {
    }

    /// <summary>
    /// Creates a page to bind to a navigation, by setting Navigation, before it is shown.
    /// The dialog manager binds it to its owner's navigation when registering it.
    /// </summary>
    public ViewNavigationWrapper()
    {
    }

    /// <inheritdoc />
    protected override void Bind(FrameworkElement view, INotifyPropertyChanged model) => view.DataContext = model;

    /// <inheritdoc />
    protected override NavigationViewCacheMode GetViewCacheMode(FrameworkElement view) => PageNavigation.GetViewCacheMode(view) ?? DefaultViewCacheMode;

    /// <inheritdoc />
    protected override object? GetTransition(FrameworkElement view) => PageNavigation.GetTransition(view);

    /// <inheritdoc />
    public override bool UsesNavigationTransition => !typeof(ContentDialog).IsAssignableFrom(ViewType);

    /// <inheritdoc />
    public override bool IsEnabled
    {
        get => Ref is not Control control || control.IsEnabled;
        set
        {
            if (Ref is Control control)
            {
                control.IsEnabled = value;
            }
        }
    }
}
