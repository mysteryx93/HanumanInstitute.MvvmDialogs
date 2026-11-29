using System.Reflection;
using System.Runtime.CompilerServices;
#if !NETFRAMEWORK
using System.Runtime.Loader;
#endif

namespace HanumanInstitute.MvvmDialogs;

// Resolves runtime view types using the app's embedded namespace rules.
// The assembly that embeds ViewLocator.json, or null to use the naming convention alone.
internal class ViewLocatorMappings(Assembly? configurationAssembly)
{
    private static readonly ConditionalWeakTable<Assembly, IReadOnlyList<ViewLocatorConfiguration.Rule>> s_rules = new();

    // Finds the configured view or falls back to the conventional view.
    // The runtime type of the view model.
    // The fully qualified view name supplied by the platform locator.
    // The framework view type for the active mode.
    // An alternate framework view type, when the platform supports one.
    // Whether to try the Avalonia desktop window suffix.
    // The matching view type, or null when no candidate is supported.
    // The embedded configuration contains invalid JSON or rules.
    // A matching rule names an assembly that cannot be loaded.
    // More than one view matches the model for the current display mode.
    internal Type? FindView(
        Type modelType,
        string conventionalName,
        Type platformView,
        Type? additionalPlatformView = null,
        bool useWindowFallback = false)
    {
        var modelAssembly = modelType.Assembly;
        var modelFullName = modelType.FullName!;
        var customName = conventionalName != DesktopViewNamingConvention.GetViewName(modelFullName);
        var windowFallback = useWindowFallback && !customName;
        var conventionWindowName = windowFallback ? DesktopViewNamingConvention.GetWindowName(modelFullName) : null;
        var conventionalView = FindCandidate(modelAssembly, conventionalName, conventionWindowName);
        if (configurationAssembly is null)
        {
            return conventionalView;
        }

        var rules = s_rules.GetValue(configurationAssembly, ReadRules);
        if (rules.Count == 0 || modelType.Namespace is not { } modelNamespace)
        {
            return conventionalView;
        }

        var modelName = modelFullName.Substring(modelNamespace.Length + 1);
        var modelAssemblyName = modelAssembly.GetName().Name;
        Type? selected = null;

        foreach (var rule in rules)
        {
            var viewPrefix = rule.GetViewPrefix(modelNamespace);
            if (viewPrefix is null ||
                (rule.ModelAssembly is { } assemblyName && !string.Equals(assemblyName, modelAssemblyName, StringComparison.OrdinalIgnoreCase)) ||
                GetAssembly(configurationAssembly, rule.ModelAssembly, "Model") != modelAssembly)
            {
                continue;
            }

            var viewAssembly = GetAssembly(configurationAssembly, rule.ViewAssembly, "View");
            var viewName = customName ? conventionalName : viewPrefix + rule.GetViewName(modelName);
            var windowName = windowFallback ? viewPrefix + rule.GetViewName(modelName, window: true) : null;
            var view = FindCandidate(viewAssembly, viewName, windowName);
            if (view is null)
            {
                continue;
            }
            if (selected is not null && selected != view)
            {
                throw new InvalidOperationException(
                    $"{ViewLocatorConfiguration.FileName} maps view model '{modelFullName}' " +
                    $"to both '{selected.AssemblyQualifiedName}' and '{view.AssemblyQualifiedName}'.");
            }
            selected = view;
        }

        return selected ?? conventionalView;

        // Applies the same display-mode check to conventional and configured candidates.
        Type? FindCandidate(Assembly assembly, string name, string? fallbackName)
        {
            var view = assembly.GetType(name);
            if (IsSupportedView(view))
            {
                return view;
            }
            if (fallbackName is not null && fallbackName != name)
            {
                view = assembly.GetType(fallbackName);
                if (IsSupportedView(view))
                {
                    return view;
                }
            }
            return null;
        }

        // Checks whether a type can act as a view in the active display mode.
        bool IsSupportedView(Type? view) =>
            view is not null && view != modelType &&
            (platformView.IsAssignableFrom(view) || additionalPlatformView?.IsAssignableFrom(view) == true || typeof(IView).IsAssignableFrom(view));
    }

    // Loads a named assembly using the configuration owner's load context.
    private static Assembly GetAssembly(Assembly owner, string? assemblyName, string role)
    {
        if (assemblyName is null || string.Equals(assemblyName, owner.GetName().Name, StringComparison.OrdinalIgnoreCase))
        {
            return owner;
        }

        try
        {
            var name = new AssemblyName(assemblyName);
#if NETFRAMEWORK
            return Assembly.Load(name);
#else
            return AssemblyLoadContext.GetLoadContext(owner)?.LoadFromAssemblyName(name) ?? Assembly.Load(name);
#endif
        }
        catch (IOException ex)
        {
            throw new TypeLoadException(
                $"{role} assembly '{assemblyName}' in {ViewLocatorConfiguration.FileName} could not be loaded.",
                ex);
        }
    }

    // Reads the app's configuration without touching the filesystem.
    private static IReadOnlyList<ViewLocatorConfiguration.Rule> ReadRules(Assembly owner)
    {
        using var stream = owner.GetManifestResourceStream(ViewLocatorConfiguration.FileName);
        if (stream is null)
        {
            return Array.Empty<ViewLocatorConfiguration.Rule>();
        }

        var errors = new List<string>();
        using var reader = new StreamReader(stream);
        var rules = ViewLocatorConfiguration.Read(reader.ReadToEnd(), errors);
        return errors.Count == 0
            ? rules
            : throw new FormatException(
                $"{ViewLocatorConfiguration.FileName} in '{owner.GetName().Name}' is invalid. " +
                string.Join(". ", errors));
    }
}
