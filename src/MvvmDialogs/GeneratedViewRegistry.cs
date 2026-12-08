using System.Runtime.CompilerServices;

namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Stores view definitions by exact ViewModel type for generated or custom locators.
/// </summary>
public class GeneratedViewRegistry
{
    private readonly ConditionalWeakTable<Type, Registration> _views = new();

    /// <summary>
    /// Registers a view for a model type. The first factory for a given view type is retained.
    /// Registering a different view type for the same model records a conflict for lookup.
    /// </summary>
    /// <param name="viewModel">The exact model type to register.</param>
    /// <param name="definition">The view type and its factory.</param>
    /// <exception cref="ArgumentNullException">The model type is null.</exception>
    public void Register(Type viewModel, ViewDefinition definition)
    {
        var registration = _views.GetValue(viewModel, _ => new(definition));
        if (registration.Definition.ViewType != definition.ViewType)
        {
            registration.ConflictingView = definition.ViewType.AssemblyQualifiedName;
        }
    }

    /// <summary>
    /// Looks up the view definition for an exact model type.
    /// </summary>
    /// <param name="viewModel">The exact model type to look up.</param>
    /// <returns>The view definition, or null if the model has no registration.</returns>
    /// <exception cref="ArgumentNullException">The model type is null.</exception>
    /// <exception cref="InvalidOperationException">Different view types were registered for the model.</exception>
    public ViewDefinition? Locate(Type viewModel)
    {
        if (!_views.TryGetValue(viewModel, out var registration))
        {
            return null;
        }
        if (registration.ConflictingView is { } other)
        {
            throw new InvalidOperationException(
                $"Conflicting generated mappings for {viewModel.FullName}: {registration.Definition.ViewType.AssemblyQualifiedName} and {other}.");
        }
        return registration.Definition;
    }

    /// <summary>
    /// Creates the error for a model without a generated view mapping.
    /// </summary>
    /// <param name="viewModel">The model type without a mapping.</param>
    /// <param name="expectedView">The conventional view name.</param>
    /// <param name="mode">An optional display-mode phrase.</param>
    /// <returns>The missing-mapping exception.</returns>
    public static TypeLoadException MissingMapping(Type viewModel, string expectedView, string mode = "") =>
        new(
            $"No generated mapping for view model {viewModel.FullName} to expected dialog view {expectedView}{mode}. " +
            $"Build convention pairs with HanumanInstitute.MvvmDialogs.Generators, configure {ViewLocatorConfiguration.FileName} for namespace and assembly mappings, " +
            "or supply a view locator to DialogManager.");

    // Keeps the original definition and records a conflict for lookup outside module initialization.
    private class Registration(ViewDefinition definition)
    {
        // Gets the first definition registered for the model.
        internal ViewDefinition Definition { get; } = definition;

        // Identifies a competing view when multiple registrations disagree.
        internal volatile string? ConflictingView;
    }
}
