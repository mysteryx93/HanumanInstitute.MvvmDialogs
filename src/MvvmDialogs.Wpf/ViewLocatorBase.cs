namespace HanumanInstitute.MvvmDialogs.Wpf;

/// <summary>
/// Base implementation of WPF ViewLocator. Override GetViewName to customize paths.
/// </summary>
public class ViewLocatorBase : IViewLocator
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

    /// <summary>
    /// Returns the view type name for specified view model type.
    /// By default, it replaces 'ViewModel' with 'View'.
    /// </summary>
    /// <param name="viewModel">The view model to get the view type for.</param>
    /// <returns>The view type name.</returns>
    protected virtual string GetViewName(object viewModel) => ViewNamingConvention.GetViewName(viewModel.GetType().FullName!);

    /// <summary>
    /// Creates a view based on the specified view model.
    /// </summary>
    /// <param name="viewModel">The view model to create a view for.</param>
    /// <exception cref="TypeLoadException">The view or its configured assembly could not be located.</exception>
    /// <exception cref="FormatException">The embedded view locator configuration is invalid.</exception>
    /// <exception cref="InvalidOperationException">More than one view matches the model for the current display mode.</exception>
    public virtual ViewDefinition Locate(object viewModel)
    {
        var modelType = viewModel.GetType();
        var name = GetViewName(viewModel);
        var viewType = _mappings.FindView(modelType, name, typeof(Window));

        if (viewType is null)
        {
            var message = $"Dialog view of type {name} for view model {modelType.FullName} is missing.";
            const string ErrorInfo = "You can create a ViewLocator class in the project base to map your " +
                                     "view models to your views. See online documentation for more info.";
            throw new TypeLoadException(message + Environment.NewLine + ErrorInfo);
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
}
