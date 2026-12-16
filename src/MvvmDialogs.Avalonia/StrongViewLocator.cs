namespace HanumanInstitute.MvvmDialogs.Avalonia;

/// <summary>
/// Strongly-typed View Locator that does not rely on reflection.
/// </summary>
public class StrongViewLocator : StrongViewLocatorBase, IDataTemplate, IViewLocatorNavigation, INavigationWindowLocator
{
    private readonly Dictionary<Type, ViewDefinition> _navigationViews = new();
    private readonly Dictionary<Type, ViewDefinition> _navigationWindows = new();

    /// <summary>
    /// Maps a view model to a control created with its parameterless constructor.
    /// </summary>
    /// <typeparam name="TViewModel">The type of view model to register.</typeparam>
    /// <typeparam name="TView">The view type to associate with the view model.</typeparam>
    public void Register<TViewModel, TView>()
        where TViewModel : INotifyPropertyChanged
        where TView : Control, new() =>
        Register<TViewModel, TView>(static () => new TView());

    /// <summary>
    /// Maps a view model to a control created by a factory.
    /// </summary>
    /// <typeparam name="TViewModel">The type of view model to register.</typeparam>
    /// <typeparam name="TView">The view type to associate with the view model.</typeparam>
    /// <param name="factory">Creates a new view for each request.</param>
    public void Register<TViewModel, TView>(Func<TView> factory)
        where TViewModel : INotifyPropertyChanged
        where TView : Control =>
        Register<TViewModel>(new(typeof(TView), factory ?? throw new ArgumentNullException(nameof(factory))));

    /// <summary>
    /// Registers the layout around the navigation pages.
    /// </summary>
    /// <typeparam name="TLayout">The layout type to create.</typeparam>
    public void RegisterNavigationLayout<TLayout>()
        where TLayout : Control, new() =>
        Register<NavigationManager, TLayout>();

    /// <summary>
    /// Registers a factory for the layout around the navigation pages.
    /// </summary>
    /// <typeparam name="TLayout">The layout type to create.</typeparam>
    /// <param name="factory">Creates a new layout for each navigation.</param>
    public void RegisterNavigationLayout<TLayout>(Func<TLayout> factory)
        where TLayout : Control =>
        Register<NavigationManager, TLayout>(factory);

    /// <summary>
    /// Registers the desktop window that hosts navigation.
    /// </summary>
    /// <typeparam name="TWindow">The window type to create.</typeparam>
    public void RegisterNavigationWindow<TWindow>()
        where TWindow : Window, new() =>
        RegisterNavigationWindow(static () => new TWindow());

    /// <summary>
    /// Registers a factory for the desktop window that hosts navigation.
    /// </summary>
    /// <typeparam name="TWindow">The window type to create.</typeparam>
    /// <param name="factory">Creates a new window for each desktop navigation.</param>
    public void RegisterNavigationWindow<TWindow>(Func<TWindow> factory)
        where TWindow : Window =>
        AddNavigationWindow(typeof(NavigationManager), factory);

    /// <summary>
    /// Registers a window for a desktop dialog or to host navigation.
    /// </summary>
    /// <typeparam name="TViewModel">The view model type to register.</typeparam>
    /// <typeparam name="TWindow">The window type to create.</typeparam>
    public void RegisterWindow<TViewModel, TWindow>()
        where TViewModel : INotifyPropertyChanged
        where TWindow : Window, new() =>
        RegisterWindow<TViewModel, TWindow>(static () => new TWindow());

    /// <summary>
    /// Registers a factory for a desktop dialog window or a window that hosts navigation.
    /// </summary>
    /// <typeparam name="TViewModel">The view model type to register.</typeparam>
    /// <typeparam name="TWindow">The window type to create.</typeparam>
    /// <param name="factory">Creates a new window for each request.</param>
    public void RegisterWindow<TViewModel, TWindow>(Func<TWindow> factory)
        where TViewModel : INotifyPropertyChanged
        where TWindow : Window
    {
        if (typeof(INavigationHistory).IsAssignableFrom(typeof(TViewModel)))
        {
            AddNavigationWindow(typeof(TViewModel), factory);
        }
        else
        {
            Register<TViewModel, TWindow>(factory);
        }
    }

    // Registers the window independently of its navigation layout.
    private void AddNavigationWindow<TWindow>(Type navigationType, Func<TWindow> factory)
        where TWindow : Window =>
        _navigationWindows.Add(navigationType, new(typeof(TWindow), factory ?? throw new ArgumentNullException(nameof(factory))));

    /// <summary>
    /// Registers a page and a desktop window for the same view model.
    /// </summary>
    /// <typeparam name="TViewModel">The type of view model to register.</typeparam>
    /// <typeparam name="TNavView">The UserControl view associated with the view model for navigation mode.</typeparam>
    /// <typeparam name="TDesktopWindow">The Window view associated with the view model for desktop applications.</typeparam>
    public void Register<TViewModel, TNavView, TDesktopWindow>()
        where TViewModel : INotifyPropertyChanged
        where TNavView : UserControl, new()
        where TDesktopWindow : Window, new() =>
        Register<TViewModel, TNavView, TDesktopWindow>(static () => new TNavView(), static () => new TDesktopWindow());

    /// <summary>
    /// Registers factories for the page and desktop window of a view model.
    /// </summary>
    /// <typeparam name="TViewModel">The view model type to register.</typeparam>
    /// <typeparam name="TNavView">The page type for single-page navigation.</typeparam>
    /// <typeparam name="TDesktopWindow">The desktop window type to create.</typeparam>
    /// <param name="viewFactory">Creates the page for each request in navigation mode.</param>
    /// <param name="windowFactory">Creates a desktop window for each request.</param>
    /// <exception cref="ArgumentNullException">Either factory is null.</exception>
    public void Register<TViewModel, TNavView, TDesktopWindow>(Func<TNavView> viewFactory, Func<TDesktopWindow> windowFactory)
        where TViewModel : INotifyPropertyChanged
        where TNavView : UserControl
        where TDesktopWindow : Window
    {
        var view = new ViewDefinition(typeof(TNavView), viewFactory ?? throw new ArgumentNullException(nameof(viewFactory)));
        RegisterWindow<TViewModel, TDesktopWindow>(windowFactory);
        _navigationViews.Add(typeof(TViewModel), view);
    }

    /// <inheritdoc />
    protected override bool TryLocate(Type viewModelType, out ViewDefinition view) =>
        (UseSinglePageNavigation && _navigationViews.TryGetValue(viewModelType, out view)) ||
        base.TryLocate(viewModelType, out view);

    /// <inheritdoc />
    public virtual ViewDefinition? LocateNavigationWindow(INavigationHistory navigation) =>
        _navigationWindows.TryGetValue((navigation ?? throw new ArgumentNullException(nameof(navigation))).GetType(), out var window) ? window : null;

    /// <inheritdoc />
    public bool ForceSinglePageNavigation { get; set; }

    /// <inheritdoc />
    public virtual Control Build(object? data)
    {
        // Only a missing mapping shows the placeholder. A view that fails to build throws.
        if (data == null || !TryLocate(data.GetType(), out _))
        {
            return new TextBlock
            {
                Text = $"No view registered for {data?.GetType().FullName}"
            };
        }
        return (Control)Create(data);
    }

    /// <inheritdoc />
    public virtual bool Match(object? data) =>
        data is INotifyPropertyChanged && TryLocate(data.GetType(), out var view) &&
        view.TypeDerivesFrom<Control>() && !view.TypeDerivesFrom<TopLevel>();

    /// <summary>
    /// Gets whether the application runs in single-page navigation mode.
    /// </summary>
    public bool UseSinglePageNavigation => Application.Current?.ApplicationLifetime is ISingleViewApplicationLifetime || ForceSinglePageNavigation;
}
