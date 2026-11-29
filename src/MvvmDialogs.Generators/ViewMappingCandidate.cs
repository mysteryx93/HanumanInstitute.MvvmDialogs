namespace HanumanInstitute.MvvmDialogs.Generators;

// Identifies a view model and the scope in which to resolve its view.
// The view model symbol.
// The assembly to search for the view.
// The target namespace prefix, or an empty string for default lookup.
// The CLR model name supplied to the naming convention.
// The configuration location for diagnostics, if available.
// The configured naming rule, or null to use the default convention.
internal readonly struct ViewMappingCandidate(
    INamedTypeSymbol model,
    IAssemblySymbol viewAssembly,
    string viewPrefix,
    string modelName,
    Location? location,
    ViewLocatorConfiguration.Rule? rule = null)
{
    // Gets the candidate view model symbol.
    internal INamedTypeSymbol Model { get; } = model;

    // Gets the assembly in which to look for the view.
    internal IAssemblySymbol ViewAssembly { get; } = viewAssembly;

    // Gets the namespace prefix supplied by the mapping rule.
    internal string ViewPrefix { get; } = viewPrefix;

    // Gets the model name consumed by the view naming convention.
    internal string ModelName { get; } = modelName;

    // Gets the target name using the configured suffix or the default convention.
    // Whether to use the Avalonia desktop suffix.
    // The CLR name of the candidate view.
    internal string GetViewName(bool window = false) => ViewPrefix + (rule is not null
        ? rule.GetViewName(ModelName, window)
        : window
            ? DesktopViewNamingConvention.GetWindowName(ModelName)
            : DesktopViewNamingConvention.GetViewName(ModelName));

    // Gets the rule location for reporting diagnostics, when configured.
    internal Location? Location { get; } = location;
}
