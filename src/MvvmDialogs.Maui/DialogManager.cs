using HanumanInstitute.MvvmDialogs.Maui.Navigation;
using Microsoft.Extensions.Logging;

namespace HanumanInstitute.MvvmDialogs.Maui;

/// <summary>
/// Routes dialogs and navigation to their registered MAUI window.
/// </summary>
public class DialogManager : DialogManagerBase<VisualElement, ViewNavigationWrapper, NavigationManager>
{
    private readonly IDispatcher _dispatcher;
    private readonly INavigationPageTransition<VisualElement>? _pageTransition;

    /// <summary>
    /// Creates a manager on the MAUI dispatcher or uses the supplied dispatcher.
    /// </summary>
    /// <param name="viewLocator">The locator used to resolve views.</param>
    /// <param name="dialogFactory">The factory used to create dialogs.</param>
    /// <param name="logger">The logger used for diagnostic messages.</param>
    /// <param name="dispatcher">The dispatcher used to access the UI thread.</param>
    /// <param name="pageTransition">The default animation of a NavigationPresenter that declares none.</param>
    public DialogManager(
        IViewLocator? viewLocator = null, IDialogFactory? dialogFactory = null,
        ILogger<DialogManager>? logger = null, IDispatcher? dispatcher = null,
        INavigationPageTransition<VisualElement>? pageTransition = null)
        : base(viewLocator ?? new ViewLocatorBase(), dialogFactory ?? new DialogFactory(), logger)
    {
        _pageTransition = pageTransition;
        _dispatcher = dispatcher ?? Dispatcher.GetForCurrentThread() ??
            throw new InvalidOperationException("Create the dialog manager on the MAUI UI thread or supply its dispatcher.");
    }

    /// <summary>
    /// Gets whether NavigationAction.NewWindow opens a window with its own navigation.
    /// Otherwise, as on mobile, the application has one window.
    /// </summary>
    public override bool OpensWindows { get; } = OperatingSystem.IsWindows() || OperatingSystem.IsMacCatalyst();

    /// <summary>
    /// Creates a window to return from the application's CreateWindow override.
    /// The view model's mapping is a MAUI view, which becomes the window's first page.
    /// </summary>
    /// <param name="viewModel">The view model to associate with the view.</param>
    public Window CreateWindow(INotifyPropertyChanged viewModel)
    {
        if (_dispatcher.IsDispatchRequired)
        {
            throw new InvalidOperationException("Create the window on the MAUI UI thread.");
        }
        return BuildWindow(viewModel, LocateView(viewModel, null), show: false).Window!;
    }

    /// <inheritdoc />
    /// <remarks>The platform opens the window in ShowWindow, so a failure has no window to close.</remarks>
    protected override Action AttachWindow(NavigationManager navigation)
    {
        navigation.AttachView(CreateNavigationWindow(navigation), CreateNavigationView(navigation));
        return static () => { };
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">No MAUI application is active.</exception>
    protected override void ShowWindow(NavigationManager navigation) =>
        (Application.Current ?? throw new InvalidOperationException("No MAUI application is active.")).OpenWindow(navigation.Window!);

    /// <summary>
    /// Creates the navigation of a new window. Override it to supply a NavigationManager subclass.
    /// </summary>
    /// <returns>A navigation that uses this manager's default transition and logger.</returns>
    protected override NavigationManager CreateNavigation() =>
        new(_pageTransition)
        {
            DialogManager = this
        };

    /// <summary>
    /// Creates the layout that the view locator maps to the navigation model, such as NavigationManagerView, which surrounds the pages.
    /// Override it to choose a layout for each window.
    /// </summary>
    /// <param name="navigation">The navigation the layout displays.</param>
    /// <returns>The layout, or null when the view locator maps none.</returns>
    /// <exception cref="TypeLoadException">The mapped layout is not a View.</exception>
    protected virtual View? CreateNavigationView(NavigationManager navigation) =>
        LocateNavigationView(navigation) is not { } definition ? null :
        definition.Create() as View ??
        throw new TypeLoadException($"The navigation layout {definition.ViewType.FullName} must be a View.");

    /// <summary>
    /// Creates the window of a navigation: the window that the view locator maps to the navigation model, such as NavigationManagerWindow,
    /// or a plain Window with the navigation-window style class. Override it to choose a window for each navigation.
    /// </summary>
    /// <param name="navigation">The navigation the window displays.</param>
    /// <returns>The window.</returns>
    /// <exception cref="TypeLoadException">The mapped window is not a Window.</exception>
    protected virtual Window CreateNavigationWindow(NavigationManager navigation) =>
        LocateNavigationWindow(navigation) is not { } definition ? new Window { StyleClass = ["navigation-window"] } :
        definition.Create() as Window ??
        throw new TypeLoadException($"The navigation window {definition.ViewType.FullName} must be a Window.");

    /// <summary>
    /// Sets the page transition for the window containing the specified view model.
    /// </summary>
    /// <param name="viewModel">A view model registered in the window.</param>
    /// <param name="transition">The page animation, or null to present pages immediately.</param>
    /// <returns>A task that completes when the transition is assigned.</returns>
    /// <exception cref="ArgumentNullException">The view model is null.</exception>
    /// <exception cref="InvalidOperationException">The view model is unregistered or the UI dispatcher has stopped.</exception>
    public async Task SetPageTransitionAsync(INotifyPropertyChanged viewModel, INavigationPageTransition<VisualElement>? transition) =>
        await DispatchAsync(() => FindNavigation(FindViewByViewModelOrThrow(viewModel ?? throw new ArgumentNullException(nameof(viewModel)))).PageTransition = transition);

    /// <inheritdoc />
    protected override bool IsDesignMode => DesignMode.IsDesignModeEnabled;

    /// <inheritdoc />
    protected override IView CreateViewWrapper(INotifyPropertyChanged viewModel, ViewDefinition viewDef)
    {
        if (!viewDef.TypeDerivesFrom<View>())
        {
            throw new TypeLoadException("A MAUI dialog must derive from View or implement IView.");
        }

        return new ViewNavigationWrapper();
    }

    /// <inheritdoc />
    protected override void Dispatch(Action action)
    {
        if (!_dispatcher.IsDispatchRequired)
        {
            action();
        }
        else if (!_dispatcher.Dispatch(action))
        {
            throw new InvalidOperationException("The MAUI dispatcher is no longer accepting work.");
        }
    }
}
