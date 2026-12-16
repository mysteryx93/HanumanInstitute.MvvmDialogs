using Windows.ApplicationModel;
using HanumanInstitute.MvvmDialogs.WinUI.Navigation;
using Microsoft.Extensions.Logging;

namespace HanumanInstitute.MvvmDialogs.WinUI;

/// <summary>
/// Routes dialog operations to the navigation of their WinUI window.
/// </summary>
public class DialogManager : DialogManagerBase<FrameworkElement, ViewNavigationWrapper, NavigationManager>
{
    private readonly DispatcherQueue _dispatcher;

    /// <summary>
    /// Creates a manager on the WinUI thread or uses the supplied dispatcher.
    /// </summary>
    /// <exception cref="InvalidOperationException">The current thread has no dispatcher and none was supplied.</exception>
    /// <param name="viewLocator">The locator used to resolve views.</param>
    /// <param name="dialogFactory">The factory used to create dialogs.</param>
    /// <param name="logger">The logger used for diagnostic messages.</param>
    /// <param name="dispatcher">The dispatcher used to access the UI thread.</param>
    public DialogManager(
        IViewLocator? viewLocator = null, IDialogFactory? dialogFactory = null,
        ILogger<DialogManager>? logger = null, DispatcherQueue? dispatcher = null)
        : base(viewLocator ?? new ViewLocatorBase(), dialogFactory ?? new DialogFactory(), logger)
    {
        _dispatcher = dispatcher ?? DispatcherQueue.GetForCurrentThread() ??
            throw new InvalidOperationException("Create the dialog manager on the WinUI thread or supply its dispatcher.");
    }

    /// <summary>
    /// Gets or sets the default animation for navigation without a page or host override.
    /// The current value applies to subsequent transitions in existing and new hosts.
    /// </summary>
    public INavigationPageTransition<FrameworkElement>? DefaultPageTransition { get; set; }

    /// <summary>
    /// Gets whether NavigationAction.NewWindow opens a window with its own navigation.
    /// Otherwise, as on mobile and in the browser, the application has one window.
    /// </summary>
    public override bool OpensWindows { get; } = !(OperatingSystem.IsAndroid() || OperatingSystem.IsIOS() || OperatingSystem.IsTvOS() ||
                                          OperatingSystem.IsMacCatalyst() || OperatingSystem.IsBrowser());

    /// <inheritdoc />
    /// <remarks>The first ownerless page opens the only window even where NewWindow is unsupported.</remarks>
    protected override bool OpensFirstWindow => true;

    /// <inheritdoc />
    /// <remarks>The window contains the layout, or its own content, or the pages directly.</remarks>
    protected override Action AttachWindow(NavigationManager navigation)
    {
        var window = CreateNavigationWindow(navigation);
        try
        {
            navigation.AttachView(window, CreateNavigationView(navigation));
            return window.Close;
        }
        catch
        {
            // BuildWindow receives the cleanup action only after attachment succeeds.
            window.Close();
            throw;
        }
    }

    /// <inheritdoc />
    protected override void ShowWindow(NavigationManager navigation) => navigation.Window!.Activate();

    /// <summary>
    /// Creates the navigation of a new window. Override it to supply a NavigationManager subclass.
    /// </summary>
    /// <returns>A navigation that uses this manager's dispatcher, default transition and logger.</returns>
    protected override NavigationManager CreateNavigation() =>
        new()
        {
            DialogManager = this
        };

    /// <summary>
    /// Creates the layout that the view locator maps to the navigation model, such as NavigationManagerView, which surrounds the pages.
    /// Override it to choose a layout for each window.
    /// </summary>
    /// <param name="navigation">The navigation the layout displays.</param>
    /// <returns>The layout, or null when the view locator maps none.</returns>
    /// <exception cref="TypeLoadException">The mapped layout is not a FrameworkElement.</exception>
    protected virtual FrameworkElement? CreateNavigationView(NavigationManager navigation) =>
        LocateNavigationView(navigation) is not { } definition ? null :
        definition.Create() as FrameworkElement ??
        throw new TypeLoadException($"The navigation layout {definition.ViewType.FullName} must be a FrameworkElement.");

    /// <summary>
    /// Creates the window of a navigation: the window that the view locator maps to the navigation model, such as NavigationManagerWindow,
    /// or a plain Window. Override it to choose a window for each navigation.
    /// </summary>
    /// <param name="navigation">The navigation the window displays.</param>
    /// <returns>The window.</returns>
    /// <exception cref="TypeLoadException">The mapped window is not a Window.</exception>
    protected virtual Window CreateNavigationWindow(NavigationManager navigation) =>
        LocateNavigationWindow(navigation) is not { } definition ? new Window() :
        definition.Create() as Window ??
        throw new TypeLoadException($"The navigation window {definition.ViewType.FullName} must be a Window.");

    /// <inheritdoc />
    protected override bool IsDesignMode => DesignMode.DesignModeEnabled;

    /// <inheritdoc />
    protected override IView CreateViewWrapper(INotifyPropertyChanged viewModel, ViewDefinition viewDef) => new ViewNavigationWrapper();

    /// <inheritdoc />
    protected override void Dispatch(Action action)
    {
        if (_dispatcher.HasThreadAccess)
        {
            action();
        }
        else if (!_dispatcher.TryEnqueue(() => action()))
        {
            throw new InvalidOperationException("The WinUI dispatcher is no longer accepting work.");
        }
    }
}
