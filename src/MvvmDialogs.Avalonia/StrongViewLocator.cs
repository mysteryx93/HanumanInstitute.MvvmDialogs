namespace HanumanInstitute.MvvmDialogs.Avalonia;

/// <summary>
/// Strongly-typed View Locator that does not rely on reflection.
/// </summary>
public class StrongViewLocator : StrongViewLocatorBase, IDataTemplate, IViewLocatorNavigation, INavigationWindowLocator
{
    private readonly Dictionary<Type, ViewDefinition> _navigationViews = new();
    private readonly Dictionary<Type, ViewDefinition> _navigationWindows = new();

    /// <summary>
    /// Registers specified views as being associated with specified view model type.
    /// A window registered for a navigation model, usually NavigationManager, is the window of each navigation window.
    /// </summary>
    /// <typeparam name="TViewModel">The type of view model to register.</typeparam>
    /// <typeparam name="TView">The view type to associate with the view model.</typeparam>
    public void Register<TViewModel, TView>()
        where TViewModel : INotifyPropertyChanged
        where TView : Control, new() =>
        AddRegistration<TViewModel>(new ViewDefinition(typeof(TView), () => new TView()));

    /// <summary>
    /// Registers a factory that creates the view associated with specified view model type.
    /// A window registered for a navigation model, usually NavigationManager, is the window of each navigation window.
    /// </summary>
    /// <typeparam name="TViewModel">The type of view model to register.</typeparam>
    /// <typeparam name="TView">The view type to associate with the view model.</typeparam>
    /// <param name="factory">Creates a new view for each request.</param>
    public void Register<TViewModel, TView>(Func<TView> factory)
        where TViewModel : INotifyPropertyChanged
        where TView : Control =>
        AddRegistration<TViewModel>(new ViewDefinition(typeof(TView), factory ?? throw new ArgumentNullException(nameof(factory))));

    // A navigation model's window is the frame of each navigation window, apart from the layout view inside it.
    private void AddRegistration<TViewModel>(ViewDefinition definition)
        where TViewModel : INotifyPropertyChanged
    {
        if (typeof(INavigationHistory).IsAssignableFrom(typeof(TViewModel)) && definition.TypeDerivesFrom<Window>())
        {
            _navigationWindows.Add(typeof(TViewModel), definition);
        }
        else
        {
            Register<TViewModel>(definition);
        }
    }

    /// <summary>
    /// Registers a window for a desktop dialog, or for a navigation model, the window of each navigation window.
    /// </summary>
    /// <typeparam name="TViewModel">The view model type to register.</typeparam>
    /// <typeparam name="TWindow">The window type to create.</typeparam>
    public void RegisterWindow<TViewModel, TWindow>()
        where TViewModel : INotifyPropertyChanged
        where TWindow : Window, new() =>
        Register<TViewModel, TWindow>();

    /// <summary>
    /// Registers both display modes for a view model so lookup can select the active mode.
    /// For a navigation model, usually NavigationManager, registers the layout view and the window that contains it on desktop.
    /// </summary>
    /// <typeparam name="TViewModel">The type of view model to register.</typeparam>
    /// <typeparam name="TNavView">The UserControl view associated with the view model for navigation mode.</typeparam>
    /// <typeparam name="TDesktopWindow">The Window view associated with the view model for desktop applications.</typeparam>
    public void Register<TViewModel, TNavView, TDesktopWindow>()
        where TViewModel : INotifyPropertyChanged
        where TNavView : UserControl, new()
        where TDesktopWindow : Window, new()
    {
        RegisterWindow<TViewModel, TDesktopWindow>();
        _navigationViews.Add(typeof(TViewModel), new(typeof(TNavView), static () => new TNavView()));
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
