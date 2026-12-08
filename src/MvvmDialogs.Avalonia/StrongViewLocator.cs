namespace HanumanInstitute.MvvmDialogs.Avalonia;

/// <summary>
/// Strongly-typed View Locator that does not rely on reflection.
/// </summary>
public class StrongViewLocator : StrongViewLocatorBase, IDataTemplate, IViewLocatorNavigation
{
    private readonly Dictionary<Type, ViewDefinition> _navigationViews = new();

    /// <summary>
    /// Registers specified views as being associated with specified view model type.
    /// </summary>
    /// <typeparam name="TViewModel">The type of view model to register.</typeparam>
    /// <typeparam name="TView">The view type to associate with the view model.</typeparam>
    public void Register<TViewModel, TView>()
        where TViewModel : INotifyPropertyChanged
        where TView : Control, new() =>
        Register<TViewModel>(new(typeof(TView), () => new TView()));

    /// <summary>
    /// Registers a window for a desktop dialog.
    /// </summary>
    /// <typeparam name="TViewModel">The view model type to register.</typeparam>
    /// <typeparam name="TWindow">The window type to create.</typeparam>
    public void RegisterWindow<TViewModel, TWindow>()
        where TViewModel : INotifyPropertyChanged
        where TWindow : Window, new() =>
        Register<TViewModel, TWindow>();

    /// <summary>
    /// Registers both display modes for a view model so lookup can select the active mode.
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

    /// <summary>
    /// Gets or sets whether to force single-page navigation. Setting this to true can allow running in single-page mode on desktop.
    /// </summary>
    public virtual bool ForceSinglePageNavigation
    {
        get => _forceSinglePageNavigation;
        set
        {
            if (Registrations.Count > 0 || _navigationViews.Count > 0)
            {
                throw new InvalidOperationException("ForceSinglePageNavigation must be set before registering views.");
            }
            _forceSinglePageNavigation = value;
        }
    }
    private bool _forceSinglePageNavigation;

    /// <inheritdoc />
    public virtual Control Build(object? data)
    {
        try
        {
            return (Control)Create(data!);
        }
        catch (Exception)
        {
            return new TextBlock
            {
                Text = $"No view registered for {data?.GetType().FullName}"
            };
        }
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
