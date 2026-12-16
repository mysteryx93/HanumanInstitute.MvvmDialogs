#pragma warning disable CS1591
#pragma warning disable CS8618
namespace HanumanInstitute.MvvmDialogs.Avalonia.Navigation;

/// <summary>
/// Class wrapping an instance of Avalonia <see cref="UserControl"/> within <see cref="IView"/>.
/// </summary>
public class ViewNavigationWrapper : NavigationPageBase<ViewNavigationWrapper, UserControl, NavigationManager>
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
    protected override void Bind(UserControl view, INotifyPropertyChanged model) => view.DataContext = model;

    /// <inheritdoc />
    protected override NavigationViewCacheMode GetViewCacheMode(UserControl view) =>
        PageNavigation.GetViewCacheMode(view) ?? DefaultViewCacheMode;

    /// <inheritdoc />
    protected override object? GetTransition(UserControl view) => PageNavigation.GetTransition(view);

    /// <summary>
    /// Gets the control that owns this page's overlays: the page on display while this page confirms closure, otherwise this page.
    /// </summary>
    /// <returns>The overlay owner, or null when the page has no view.</returns>
    public Control? GetOverlayOwner() => IsConfirming ? Navigation.CurrentView : Ref;

    /// <inheritdoc />
    public override bool IsEnabled
    {
        get => Ref?.IsEnabled ?? true;
        set
        {
            if (Ref is { } view)
            {
                view.IsEnabled = value;
            }
        }
    }
}
