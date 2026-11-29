using System.Runtime.CompilerServices;

namespace HanumanInstitute.MvvmDialogs;

// Stores generated view definitions by exact view model type.
internal class GeneratedViewRegistry
{
    private readonly ConditionalWeakTable<Type, Registration> _views = new();

    // Adds a generated view registration.
    // The exact model type that keys the registration.
    // The generated view type and its factory.
    internal void Register(Type viewModel, ViewDefinition definition)
    {
        var registration = _views.GetValue(viewModel, _ => new(definition));
        if (registration.Definition.ViewType != definition.ViewType)
        {
            registration.ConflictingView = definition.ViewType.AssemblyQualifiedName;
        }
    }

    // Looks up a generated view definition without creating the view.
    // The exact model type to look up.
    // The generated definition, or null if the model has no registration.
    // Multiple assemblies registered different views for the model.
    internal ViewDefinition? Locate(Type viewModel)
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

    // Creates the error for an unregistered model.
    // The model type that could not be resolved.
    // The conventional view name for the model.
    // An optional display-mode phrase to append to the expected view name.
    // The missing-mapping exception.
    internal static TypeLoadException MissingMapping(Type viewModel, string expectedView, string mode = "") =>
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
