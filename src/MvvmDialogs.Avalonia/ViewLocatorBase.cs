using System.Reflection;

namespace HanumanInstitute.MvvmDialogs.Avalonia;

/// <summary>
/// Base implementation of Avalonia ViewLocator. Override GetViewName to customize paths.
/// </summary>
public class ViewLocatorBase : IDataTemplate, IViewLocator, IViewLocatorNavigation, INavigationWindowLocator
{
    private readonly ViewLocatorMappings _mappings;

    /// <summary>
    /// Reads optional view locator rules from the entry assembly.
    /// </summary>
    public ViewLocatorBase()
        : this(Assembly.GetEntryAssembly())
    {
    }

    /// <summary>
    /// Reads optional view locator rules from the specified assembly.
    /// </summary>
    /// <param name="configurationAssembly">The assembly that embeds ViewLocator.json, or null for convention lookup only.</param>
    public ViewLocatorBase(Assembly? configurationAssembly) => _mappings = new(configurationAssembly);

    /// <inheritdoc />
    public bool ForceSinglePageNavigation { get; set; }

    /// <summary>
    /// Returns the conventional view name before display-mode fallback is applied.
    /// </summary>
    /// <param name="viewModel">The view model to get the view type for.</param>
    /// <returns>The view type name.</returns>
    protected virtual string GetViewName(object viewModel) =>
        ViewNamingConvention.GetViewName(viewModel.GetType().FullName!);

    /// <inheritdoc />
    public virtual Control Build(object? data)
    {
        if (data == null)
        {
            return new TextBlock
            {
                Text = "Not Found: "
            };
        }

        try
        {
            return (Control)Create(data);
        }
        catch (MissingViewException)
        {
            var name = GetViewName(data);
            return FindContentView(data, name) is { } viewType
                ? (Control)CreateViewInstance(viewType)
                : new TextBlock
                {
                    Text = "Not Found: " + name
                };
        }
    }

    /// <inheritdoc />
    /// <exception cref="TypeLoadException">The view or its configured assembly could not be located.</exception>
    /// <exception cref="FormatException">The embedded view locator configuration is invalid.</exception>
    /// <exception cref="InvalidOperationException">More than one view matches the model for the current display mode.</exception>
    public virtual ViewDefinition Locate(object viewModel)
    {
        var modelType = viewModel.GetType();
        var name = GetViewName(viewModel);
        var navigation = UseSinglePageNavigation;
        var viewType = _mappings.FindView(modelType, name, navigation ? typeof(UserControl) : typeof(Window), useWindowFallback: !navigation);

        if (viewType is null)
        {
            var message = $"Dialog view of type {name} for view model {modelType.FullName} is missing.";
            const string ErrorInfo = "Avalonia project template includes ViewLocator in the project base. " +
                                     "You can customize it to map your view models to your views.";
            throw new MissingViewException(message + Environment.NewLine + ErrorInfo);
        }
        return new(viewType, () => CreateViewInstance(viewType));
    }

    /// <summary>
    /// The method used to create the view instance from its Type.
    /// Uses Activator.CreateInstance(Type) by default.
    /// </summary>
    /// <param name="viewType">The type to create a view for.</param>
    /// <returns>The created view.</returns>
    protected virtual object CreateViewInstance(Type viewType) => Activator.CreateInstance(viewType)!;

    /// <inheritdoc />
    public virtual object Create(object viewModel) =>
        Locate(viewModel).Create();

    /// <inheritdoc />
    public virtual bool Match(object? data)
    {
        if (data is not INotifyPropertyChanged)
        {
            return false;
        }

        try
        {
            var view = Locate(data);
            return view.TypeDerivesFrom<Control>() && !view.TypeDerivesFrom<TopLevel>();
        }
        catch (MissingViewException)
        {
            return FindContentView(data, GetViewName(data)) is not null;
        }
    }

    // A content-only model can map to a control even when the dialog locator requires a window.
    private Type? FindContentView(object model, string name)
    {
        var view = _mappings.FindView(model.GetType(), name, typeof(Control));
        return view is not null && typeof(Control).IsAssignableFrom(view) && !typeof(TopLevel).IsAssignableFrom(view) ? view : null;
    }

    /// <inheritdoc />
    public bool UseSinglePageNavigation => Application.Current?.ApplicationLifetime is ISingleViewApplicationLifetime || ForceSinglePageNavigation;

    /// <inheritdoc />
    /// <exception cref="TypeLoadException">The configured assembly could not be located.</exception>
    /// <exception cref="FormatException">The embedded view locator configuration is invalid.</exception>
    /// <exception cref="InvalidOperationException">More than one window matches the navigation model.</exception>
    public virtual ViewDefinition? LocateNavigationWindow(INavigationHistory navigation)
    {
        var viewType = _mappings.FindView(navigation.GetType(), GetViewName(navigation), typeof(Window), useWindowFallback: true);
        return viewType is null ? null : new(viewType, () => CreateViewInstance(viewType));
    }

    // Distinguishes an absent mapping from load errors raised during lookup or construction.
    private class MissingViewException(string message) : TypeLoadException(message);
}
