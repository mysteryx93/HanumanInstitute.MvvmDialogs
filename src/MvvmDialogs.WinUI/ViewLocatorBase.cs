using System.Reflection;

namespace HanumanInstitute.MvvmDialogs.WinUI;

/// <summary>
/// Locates WinUI dialogs by convention using reflection.
/// </summary>
public class ViewLocatorBase : IViewLocator, INavigationWindowLocator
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
    /// Gets the conventional view name for a view model in its assembly.
    /// </summary>
    /// <param name="viewModel">The view model whose view name to resolve.</param>
    /// <returns>The fully qualified view type name.</returns>
    protected virtual string GetViewName(object viewModel) =>
        ViewNamingConvention.GetViewName(viewModel.GetType().FullName!);

    /// <inheritdoc />
    /// <exception cref="TypeLoadException">The view or its configured assembly could not be located.</exception>
    /// <exception cref="FormatException">The embedded view locator configuration is invalid.</exception>
    /// <exception cref="InvalidOperationException">More than one view matches the model for the current display mode.</exception>
    public virtual ViewDefinition Locate(object viewModel)
    {
        var name = GetViewName(viewModel);
        var viewType = _mappings.FindView(viewModel.GetType(), name, typeof(FrameworkElement));
        if (viewType is null)
        {
            throw new TypeLoadException($"Dialog view of type {name} for view model {viewModel.GetType().FullName} is missing.");
        }

        return new ViewDefinition(viewType, () => CreateViewInstance(viewType));
    }

    /// <summary>
    /// Creates a new instance of the located view.
    /// </summary>
    /// <param name="viewType">The resolved view type to instantiate.</param>
    /// <returns>A new view instance.</returns>
    protected virtual object CreateViewInstance(Type viewType) => Activator.CreateInstance(viewType)!;

    /// <inheritdoc />
    public virtual object Create(object viewModel) => Locate(viewModel).Create();

    /// <inheritdoc />
    /// <exception cref="TypeLoadException">The configured assembly could not be located.</exception>
    /// <exception cref="FormatException">The embedded view locator configuration is invalid.</exception>
    /// <exception cref="InvalidOperationException">More than one window matches the navigation model.</exception>
    public virtual ViewDefinition? LocateNavigationWindow(INavigationHistory navigation)
    {
        var viewType = _mappings.FindView(navigation.GetType(), GetViewName(navigation), typeof(Window), useWindowFallback: true);
        return viewType is null ? null : new ViewDefinition(viewType, () => CreateViewInstance(viewType));
    }
}
