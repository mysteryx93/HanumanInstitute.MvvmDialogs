using HanumanInstitute.MvvmDialogs.WinUI.Navigation;

namespace HanumanInstitute.MvvmDialogs.WinUI;

/// <summary>
/// Registers WinUI content views, navigation windows and custom views without reflection.
/// </summary>
public class StrongViewLocator : StrongViewLocatorBase, INavigationWindowLocator
{
    private readonly Dictionary<Type, ViewDefinition> _navigationWindows = new();

    /// <summary>
    /// Registers a WinUI content view type for its view model.
    /// </summary>
    /// <typeparam name="TViewModel">The view model type to register.</typeparam>
    /// <typeparam name="TView">The view type to create.</typeparam>
    public void Register<TViewModel, TView>()
        where TViewModel : INotifyPropertyChanged
        where TView : FrameworkElement, new() =>
        Register<TViewModel>(new ViewDefinition(typeof(TView), static () => new TView()));

    /// <summary>
    /// Registers a factory that creates the view for its view model.
    /// </summary>
    /// <typeparam name="TViewModel">The view model type to register.</typeparam>
    /// <typeparam name="TView">The view type to create.</typeparam>
    /// <param name="factory">Creates a new view for each request.</param>
    public void Register<TViewModel, TView>(Func<TView> factory)
        where TViewModel : INotifyPropertyChanged
        where TView : FrameworkElement =>
        Register<TViewModel>(new ViewDefinition(typeof(TView), factory ?? throw new ArgumentNullException(nameof(factory))));

    /// <summary>
    /// Registers the layout around the navigation pages.
    /// </summary>
    /// <typeparam name="TLayout">The layout type to create.</typeparam>
    public void RegisterNavigationLayout<TLayout>()
        where TLayout : FrameworkElement, new() =>
        Register<NavigationManager, TLayout>();

    /// <summary>
    /// Registers a factory for the layout around the navigation pages.
    /// </summary>
    /// <typeparam name="TLayout">The layout type to create.</typeparam>
    /// <param name="factory">Creates a new layout for each navigation.</param>
    public void RegisterNavigationLayout<TLayout>(Func<TLayout> factory)
        where TLayout : FrameworkElement =>
        Register<NavigationManager, TLayout>(factory);

    /// <summary>
    /// Registers the window that hosts navigation.
    /// </summary>
    /// <typeparam name="TWindow">The window type to create.</typeparam>
    public void RegisterNavigationWindow<TWindow>()
        where TWindow : Window, new() =>
        RegisterWindow<NavigationManager, TWindow>();

    /// <summary>
    /// Registers a factory for the window that hosts navigation.
    /// </summary>
    /// <typeparam name="TWindow">The window type to create.</typeparam>
    /// <param name="factory">Creates a new window for each navigation.</param>
    public void RegisterNavigationWindow<TWindow>(Func<TWindow> factory)
        where TWindow : Window =>
        RegisterWindow<NavigationManager, TWindow>(factory);

    /// <summary>
    /// Registers a custom window for each navigation window, mapped to the navigation model, usually NavigationManager.
    /// The library creates, tracks and closes it, and places the layout view registered for the same model inside it.
    /// Without a layout, the window's own content hosts the pages, or the pages fill it.
    /// </summary>
    /// <typeparam name="TNavigation">The navigation model type, usually NavigationManager.</typeparam>
    /// <typeparam name="TWindow">The window type to create for each navigation window.</typeparam>
    public void RegisterWindow<TNavigation, TWindow>()
        where TNavigation : INavigationHistory
        where TWindow : Window, new() =>
        _navigationWindows.Add(typeof(TNavigation), new ViewDefinition(typeof(TWindow), static () => new TWindow()));

    /// <summary>
    /// Registers a factory for the custom window of each navigation window.
    /// </summary>
    /// <typeparam name="TNavigation">The navigation model type, usually NavigationManager.</typeparam>
    /// <typeparam name="TWindow">The window type to create for each navigation window.</typeparam>
    /// <param name="factory">Creates a new window for each navigation window.</param>
    public void RegisterWindow<TNavigation, TWindow>(Func<TWindow> factory)
        where TNavigation : INavigationHistory
        where TWindow : Window =>
        _navigationWindows.Add(typeof(TNavigation), new ViewDefinition(typeof(TWindow), factory ?? throw new ArgumentNullException(nameof(factory))));

    /// <summary>
    /// Registers both parts of each navigation window: the layout view around the pages and the window that contains it.
    /// </summary>
    /// <typeparam name="TNavigation">The navigation model type, usually NavigationManager.</typeparam>
    /// <typeparam name="TView">The layout view type to create.</typeparam>
    /// <typeparam name="TWindow">The window type to create.</typeparam>
    public void Register<TNavigation, TView, TWindow>()
        where TNavigation : INavigationHistory
        where TView : FrameworkElement, new()
        where TWindow : Window, new()
    {
        RegisterWindow<TNavigation, TWindow>();
        Register<TNavigation, TView>();
    }

    /// <inheritdoc />
    public virtual ViewDefinition? LocateNavigationWindow(INavigationHistory navigation) =>
        _navigationWindows.TryGetValue((navigation ?? throw new ArgumentNullException(nameof(navigation))).GetType(), out var window) ? window : null;
}
