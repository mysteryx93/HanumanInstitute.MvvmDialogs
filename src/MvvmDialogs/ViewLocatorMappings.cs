using System.Reflection;
using System.Runtime.CompilerServices;
#if !NETFRAMEWORK
using System.Runtime.Loader;
#endif

namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Resolves view types using the naming convention and optional embedded ViewLocator.json rules.
/// A navigation model from another assembly, such as the library's NavigationManager, maps by default to the Views namespace
/// named after the configuration assembly, such as MyApp.Views.NavigationManagerView. A rule for its namespace replaces that default.
/// </summary>
/// <param name="configurationAssembly">The assembly that embeds the rules. Null uses the naming convention alone.</param>
public class ViewLocatorMappings(Assembly? configurationAssembly)
{
    private static readonly ConditionalWeakTable<Assembly, IReadOnlyList<ViewLocatorConfiguration.Rule>> s_rules = new();

    /// <summary>
    /// Resolves a view using the default naming convention and any embedded rules.
    /// </summary>
    /// <param name="modelType">The runtime type of the ViewModel.</param>
    /// <param name="platformView">The framework view type for the active mode.</param>
    /// <param name="useWindowFallback">Whether to try the Window suffix after the View suffix.</param>
    /// <returns>The matching view type, or null if no supported view matches.</returns>
    /// <exception cref="ArgumentNullException">The model type is null.</exception>
    /// <exception cref="FormatException">The embedded configuration contains invalid JSON or rules.</exception>
    /// <exception cref="TypeLoadException">A matching rule names an assembly that cannot be loaded.</exception>
    /// <exception cref="InvalidOperationException">More than one configured view matches the model.</exception>
    public Type? FindView(Type modelType, Type platformView, bool useWindowFallback = false) =>
        FindView(modelType, ViewNamingConvention.GetViewName(modelType.CheckNotNull().FullName!),
            platformView, useWindowFallback);

    /// <summary>
    /// Resolves a view using a supplied name and any embedded rules.
    /// </summary>
    /// <param name="modelType">The runtime type of the ViewModel.</param>
    /// <param name="conventionalName">The fully qualified view name to look for.</param>
    /// <param name="platformView">The framework view type for the active mode.</param>
    /// <param name="useWindowFallback">Whether to try the Window suffix when the name follows the default convention.</param>
    /// <returns>The matching view type, or null if no supported view matches.</returns>
    /// <exception cref="ArgumentNullException">The model type is null.</exception>
    /// <exception cref="FormatException">The embedded configuration contains invalid JSON or rules.</exception>
    /// <exception cref="TypeLoadException">A matching rule names an assembly that cannot be loaded.</exception>
    /// <exception cref="InvalidOperationException">More than one configured view matches the model.</exception>
    public Type? FindView(Type modelType, string conventionalName, Type platformView, bool useWindowFallback = false)
    {
        var modelAssembly = modelType.CheckNotNull().Assembly;
        var modelFullName = modelType.FullName!;
        var customName = conventionalName != ViewNamingConvention.GetViewName(modelFullName);
        var windowFallback = useWindowFallback && !customName;
        var conventionWindowName = windowFallback ? ViewNamingConvention.GetWindowName(modelFullName) : null;
        var conventionalView = FindCandidate(modelAssembly, conventionalName, conventionWindowName);
        if (configurationAssembly is null || modelType.Namespace is not { } modelNamespace)
        {
            return conventionalView;
        }

        var rules = s_rules.GetValue(configurationAssembly, ReadRules);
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

        return selected ?? conventionalView ?? FindInAppViews();

        // A navigation model lives in the library, so its conventional view is in the app's Views namespace.
        Type? FindInAppViews()
        {
            if (customName || modelAssembly == configurationAssembly || !typeof(INavigationHistory).IsAssignableFrom(modelType) ||
                rules.Any(x => x.GetViewPrefix(modelNamespace) is not null))
            {
                return null;
            }
            var viewPrefix = configurationAssembly.GetName().Name + ".Views.";
            return FindCandidate(
                configurationAssembly,
                viewPrefix + ViewNamingConvention.GetViewName(modelName),
                windowFallback ? viewPrefix + ViewNamingConvention.GetWindowName(modelName) : null);
        }

        // Applies the same display-mode check to conventional and configured candidates.
        Type? FindCandidate(Assembly assembly, string name, string? fallbackName)
        {
            var view = GetViewType(assembly, name);
            if (IsSupportedView(view))
            {
                return view;
            }
            if (fallbackName is not null && fallbackName != name)
            {
                view = GetViewType(assembly, fallbackName);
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
            (platformView.IsAssignableFrom(view) || typeof(IView).IsAssignableFrom(view));
    }

    // Preserves the difference between an absent type and a type that failed to load.
    private static Type? GetViewType(Assembly assembly, string typeName)
    {
        try
        {
            return assembly.GetType(typeName);
        }
        catch (TypeLoadException ex)
        {
            throw new MappingLoadException(
                $"View type '{typeName}' in assembly '{assembly.GetName().Name}' could not be loaded.",
                ex);
        }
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
            throw new MappingLoadException(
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

    /// <summary>
    /// Identifies reflection failures while resolving a view or its assembly.
    /// </summary>
    internal class MappingLoadException(string message, Exception innerException) : TypeLoadException(message, innerException);
}
