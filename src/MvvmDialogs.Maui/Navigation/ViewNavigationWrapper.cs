namespace HanumanInstitute.MvvmDialogs.Maui.Navigation;

/// <summary>
/// Wraps a MAUI view as a page in a window's navigation.
/// </summary>
public class ViewNavigationWrapper : NavigationPageBase<ViewNavigationWrapper, VisualElement, NavigationManager>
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
    protected override void Bind(VisualElement view, INotifyPropertyChanged model) => view.BindingContext = model;

    /// <inheritdoc />
    protected override NavigationViewCacheMode GetViewCacheMode(VisualElement view) => PageNavigation.GetViewCacheMode(view) ?? DefaultViewCacheMode;

    /// <inheritdoc />
    protected override object? GetTransition(VisualElement view) => PageNavigation.GetTransition(view);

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
