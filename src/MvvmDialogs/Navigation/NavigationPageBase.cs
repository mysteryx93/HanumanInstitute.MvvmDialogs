#if NET6_0_OR_GREATER
namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Base of a page wrapper presented by the navigation of one window. Its requests go to its navigation, and the
/// navigation's dialog manager supplies the defaults and the view model's close decision.
/// </summary>
/// <typeparam name="TPage">The platform page wrapper that derives from this class.</typeparam>
/// <typeparam name="TView">The platform view type of a page.</typeparam>
/// <typeparam name="TNavigation">The platform navigation of one window.</typeparam>
public abstract class NavigationPageBase<TPage, TView, TNavigation> : NavigationEntry<TView>, INavigationPresentation, INavigationPage<TNavigation>
    where TPage : NavigationPageBase<TPage, TView, TNavigation>
    where TView : class
    where TNavigation : class, INavigationManager<TPage>
{
    /// <summary>
    /// Creates a page to bind to a navigation, by setting Navigation, before it is shown.
    /// The dialog manager binds it to its owner's navigation when registering it.
    /// </summary>
    protected NavigationPageBase() => Navigation = null!;

    /// <summary>
    /// Creates a page in a navigation.
    /// </summary>
    /// <param name="navigation">The navigation that presents the page.</param>
    protected NavigationPageBase(TNavigation navigation) => Navigation = navigation;

    /// <summary>
    /// Gets or sets the navigation that presents this page. Set it before the page is shown.
    /// The dialog manager binds a page to its owner's navigation when registering it.
    /// </summary>
    public TNavigation Navigation { get; set; }

    private TPage Self => (TPage)this;

    /// <inheritdoc />
    /// <remarks>An open page creates its view on demand. A closed page that released its view returns null.</remarks>
    public override object RefObj => Ref ?? (Navigation.IsOpen(Self) ? Realize() : null)!;

    /// <summary>
    /// Gets the cache mode of a page whose view declares none: the dialog manager's DefaultViewCacheMode, or WeakCache without a dialog manager.
    /// </summary>
    protected NavigationViewCacheMode DefaultViewCacheMode => Navigation?.DialogManager?.DefaultViewCacheMode ?? NavigationViewCacheMode.WeakCache;

    // The history action of IView requests, which have no parameter for it.
    private NavigationAction DefaultNavigationAction => Navigation.DialogManager?.DefaultNavigationAction ?? NavigationAction.Push;

    /// <inheritdoc />
    public override bool IsVisible => Navigation.IsCurrent(Self);

    /// <inheritdoc />
    Task INavigationPresentation.ShowAsync(IView? source, NavigationAction history, CancellationToken token) =>
        Navigation.ShowAsync(Self, source, history, token);

    /// <inheritdoc />
    public override void Show(IView? owner) => Navigation.Show(Self, DefaultNavigationAction);

    /// <inheritdoc />
    public override Task ShowDialogAsync(IView owner) => Navigation.ShowDialogAsync(Self, owner);

    /// <inheritdoc />
    public override bool Activate() => Navigation.Activate(Self, DefaultNavigationAction);

    /// <inheritdoc />
    protected override Task CloseAsync() => Navigation.CloseAsync(Self);

    /// <inheritdoc />
    /// <remarks>The view model approves through the dialog manager of the page's navigation. Without one, the page closes.</remarks>
    protected override Task<bool> ConfirmCloseAsync() =>
        Navigation?.DialogManager is { } manager ? manager.ConfirmViewClosingAsync(this) : Task.FromResult(true);
}
#endif
