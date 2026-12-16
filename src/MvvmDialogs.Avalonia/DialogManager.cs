using System.Runtime.CompilerServices;
using Avalonia.Animation;
using Avalonia.Media;
using Microsoft.Extensions.Logging;

namespace HanumanInstitute.MvvmDialogs.Avalonia;

/// <summary>
/// DialogManager for Avalonia.
/// </summary>
public class DialogManager : DialogManagerBase<ContentControl, ViewNavigationWrapper, NavigationManager>
{
    private readonly ConditionalWeakTable<Window, IView> _windows = new();
    private readonly IPageTransition? _pageTransition;
    private readonly IDispatcher _dispatcher;

    /// <summary>
    /// Creates an Avalonia dialog manager. With page navigation, a single-view application gets its navigation,
    /// and on desktop each navigation window gets its own. Without an application lifetime, as in headless tests,
    /// the navigation displays in the mapped window, which the app shows, or else in the mapped layout.
    /// </summary>
    /// <param name="viewLocator">Maps view models to Avalonia views, and NavigationManager to an optional layout and window.</param>
    /// <param name="dialogFactory">Creates framework dialogs.</param>
    /// <param name="logger">Receives dialog log messages.</param>
    /// <param name="dispatcher">Dispatches view operations to the UI thread.</param>
    /// <param name="pageTransition">The default animation of a NavigationPresenter that declares none.</param>
    /// <exception cref="TypeLoadException">The layout mapped to NavigationManager is not a control, or is a window.</exception>
    public DialogManager(
        IViewLocator? viewLocator = null, IDialogFactory? dialogFactory = null,
        ILogger<DialogManager>? logger = null, IDispatcher? dispatcher = null,
        IPageTransition? pageTransition = null)
        :
        base(viewLocator ?? new ViewLocatorBase(), dialogFactory ?? new DialogFactory(), logger)
    {
        _dispatcher = dispatcher ?? Dispatcher.UIThread;
        _pageTransition = pageTransition;
        var lifetime = Application.Current?.ApplicationLifetime;
        UsesNavigation = lifetime is ISingleViewApplicationLifetime || ViewLocator is IViewLocatorNavigation { UseSinglePageNavigation: true };
        OpensWindows = UsesNavigation && lifetime is IClassicDesktopStyleApplicationLifetime;
        if (UsesNavigation && !OpensWindows)
        {
            var navigation = AddNavigation();
            var layout = CreateNavigationView(navigation);
            if (lifetime is ISingleViewApplicationLifetime single)
            {
                layout ??= new NavigationPresenter();
                single.MainView = layout;
                navigation.AttachView(layout);
            }
            // Without a lifetime, as in headless tests, the app shows the mapped window, which contains the layout.
            else if (LocateNavigationWindow(navigation) is { } definition)
            {
                navigation.AttachView(CreateWindow(definition), layout);
            }
            else if (layout != null)
            {
                navigation.AttachView(layout);
            }
        }
    }

    /// <summary>
    /// Gets whether views are pages presented by navigation rather than windows.
    /// </summary>
    public override bool UsesNavigation { get; }

    /// <summary>
    /// Gets whether NavigationAction.NewWindow opens a window with its own navigation.
    /// Otherwise the application has a single navigation, as in a single-view application.
    /// </summary>
    public override bool OpensWindows { get; }

    /// <summary>
    /// Creates the navigation of a new window, or of a single-view application. Override it to supply a NavigationManager subclass.
    /// The constructor calls it for a single-view application, before a derived constructor runs.
    /// </summary>
    /// <returns>A navigation that uses this manager's default transition and logs through its logger.</returns>
    protected override NavigationManager CreateNavigation() =>
        new(_pageTransition)
        {
            DialogManager = this
        };

    /// <summary>
    /// Creates the layout that the view locator maps to NavigationManager, such as NavigationManagerView, which surrounds the pages.
    /// Override it to choose a layout for each navigation. The constructor calls it for a single-view application, before a derived constructor runs.
    /// </summary>
    /// <param name="navigation">The navigation the layout displays.</param>
    /// <returns>The layout, or null when the view locator maps none.</returns>
    /// <exception cref="TypeLoadException">The mapped layout is not a control, or is a window.</exception>
    protected virtual Control? CreateNavigationView(NavigationManager navigation) =>
        LocateNavigationView(navigation) is not { } layout ? null :
        layout.Create() is Control control and not TopLevel ? control :
        throw new TypeLoadException($"The navigation layout {layout.ViewType.FullName} must be a control that is not a window. Map a navigation window with RegisterNavigationWindow.");

    /// <summary>
    /// Creates the desktop window of a navigation: the window that the view locator maps to NavigationManager, such as NavigationManagerWindow,
    /// or a plain Window with the navigation-window style class. Override it to choose a window for each navigation.
    /// </summary>
    /// <param name="navigation">The navigation the window displays.</param>
    /// <returns>The window.</returns>
    /// <exception cref="TypeLoadException">The mapped window is not a Window.</exception>
    protected virtual Window CreateNavigationWindow(NavigationManager navigation)
    {
        if (LocateNavigationWindow(navigation) is { } definition)
        {
            return CreateWindow(definition);
        }
        var window = new Window();
        window.Classes.Add("navigation-window");
        return window;
    }

    // Creates a mapped navigation window.
    private static Window CreateWindow(ViewDefinition definition) =>
        definition.Create() as Window ?? throw new TypeLoadException($"The navigation window {definition.ViewType.FullName} must be a Window.");

    /// <inheritdoc />
    /// <remarks>The window contains the layout, or its own content, or the pages directly.</remarks>
    protected override Action AttachWindow(NavigationManager navigation)
    {
        var window = CreateNavigationWindow(navigation);
        navigation.AttachView(window, CreateNavigationView(navigation));
        window.Closed += (_, _) => MainWindowClosed(window);
        return window.Close;
    }

    /// <inheritdoc />
    /// <remarks>The first window becomes the application's main window.</remarks>
    protected override void ShowWindow(NavigationManager navigation)
    {
        var window = navigation.Window!;
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: null } desktop)
        {
            desktop.MainWindow = window;
        }
        window.Show();
    }

    // The next oldest window becomes the desktop lifetime's main window.
    private void MainWindowClosed(Window window)
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop &&
            ReferenceEquals(desktop.MainWindow, window))
        {
            // The closed window's navigation may not be released yet.
            desktop.MainWindow = Navigations.Select(x => x.Window).OfType<Window>().FirstOrDefault(x => x != window);
        }
    }

    /// <inheritdoc />
    protected override bool IsDesignMode => Design.IsDesignMode;

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">The view model is registered in another window.</exception>
    public override IDisposable RegisterView(INotifyPropertyChanged viewModel, IView dialog, IView? owner = null)
    {
        if (dialog is not ViewWrapper wrapper)
        {
            return base.RegisterView(viewModel, dialog, owner);
        }

        var window = wrapper.Ref;
        _windows.Add(window, dialog);
        return SubscribeToViewEvents(viewModel, dialog, true, Closing, () => _windows.Remove(window));

        void Closing(object? sender, CancelEventArgs e)
        {
            var reason = (e as WindowClosingEventArgs)?.CloseReason ?? WindowCloseReason.WindowClosing;
            // Avalonia visits children first. The nearest managed owner handles their request.
            if (reason == WindowCloseReason.OwnerWindowClosing &&
                window.Owner is Window ownerWindow && FindManagedWindow(ownerWindow) != null)
            {
                return;
            }

            if (reason is WindowCloseReason.WindowClosing or WindowCloseReason.OwnerWindowClosing)
            {
                CloseBranch(dialog, e);
            }
            else if (!e.Cancel && !dialog.ClosingConfirmed)
            {
                if (IsClosePending(dialog))
                {
                    e.Cancel = true;
                }
                else
                {
                    View_Closing(dialog, e);
                }
            }
        }
    }

    // Keep one wrapper identity for the lifetime of a managed window.
    private IView? FindManagedWindow(Window window) => _windows.TryGetValue(window, out var view) ? view : null;

    private IView? FindOrWrapWindow(Window? window) =>
        window == null ? null : FindManagedWindow(window) ?? window.AsWrapper();

    /// <inheritdoc />
    protected override IEnumerable<IView>? GetOwnedViews(IView owner)
    {
        var window = (Window)owner.RefObj;
        if (FindManagedWindow(window) != owner)
        {
            return null;
        }
        if (window.ClosingBehavior != WindowClosingBehavior.OwnerAndChildWindows)
        {
            return Array.Empty<IView>();
        }
        return window.OwnedWindows.Select(FindManagedWindow).OfType<IView>();
    }

    /// <inheritdoc />
    protected override IView CreateViewWrapper(INotifyPropertyChanged viewModel, ViewDefinition viewDef)
    {
        var expectedType = UsesNavigation ? typeof(UserControl) : typeof(Window);
        if (!expectedType.IsAssignableFrom(viewDef.ViewType))
        {
            throw new TypeLoadException(
                $"Dialog view {viewDef.ViewType.FullName} for {viewModel.GetType().FullName} must derive from {expectedType.FullName}.");
        }
        return UsesNavigation
            ? new ViewNavigationWrapper()
            : new ViewWrapper { Logger = Logger };
    }

    private static IEnumerable<Window> Windows =>
        (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Windows ?? Array.Empty<Window>();

    /// <summary>
    /// Sets the page transition for the window containing the specified view model.
    /// </summary>
    /// <param name="viewModel">A view model registered in the window.</param>
    /// <param name="transition">The page animation, or null to present pages immediately.</param>
    /// <returns>A task that completes when the transition is assigned.</returns>
    /// <exception cref="ArgumentNullException">The view model is null.</exception>
    /// <exception cref="InvalidOperationException">The view model is unregistered.</exception>
    public async Task SetPageTransitionAsync(INotifyPropertyChanged viewModel, IPageTransition? transition) =>
        await DispatchAsync(() => FindNavigation(FindViewByViewModelOrThrow(viewModel ?? throw new ArgumentNullException(nameof(viewModel)))).PageTransition = transition);

    /// <inheritdoc />
    public override IView? FindViewByViewModel(INotifyPropertyChanged viewModel)
    {
        if (UsesNavigation)
        {
            return base.FindViewByViewModel(viewModel);
        }
        var window = Windows.FirstOrDefault(x => ReferenceEquals(viewModel, x.DataContext));
        return FindOrWrapWindow(window) ?? FindRegisteredView(viewModel);
    }

    /// <inheritdoc />
    /// <remarks>With page navigation, returns the current page of the main window, which owns ownerless framework dialogs.</remarks>
    public override IView? GetMainWindow()
    {
        if (UsesNavigation)
        {
            return base.GetMainWindow();
        }

        return FindOrWrapWindow((Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow);
    }

    /// <inheritdoc />
    public override IView? GetDummyWindow()
    {
        if (UsesNavigation)
        {
            return null;
        }

        var parent = new Window
        {
            Height = 1,
            Width = 1,
            WindowDecorations = WindowDecorations.None,
            ShowInTaskbar = false,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Background = Brushes.Transparent
        };
        parent.Show();
        return parent.AsWrapper();
    }

    /// <inheritdoc />
    protected override void Dispatch(Action action)
    {
        if (_dispatcher.CheckAccess())
        {
            action();
        }
        else
        {
            _dispatcher.Post(action, DispatcherPriority.Render);
        }
    }
}
