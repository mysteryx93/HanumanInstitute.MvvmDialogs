namespace HanumanInstitute.MvvmDialogs.Generators;

// Resolves conventional view mappings against source and referenced assemblies.
// The generator context for cancellation and diagnostics.
// The consumer compilation used to resolve types.
internal class ViewMappingResolver(SourceProductionContext context, Compilation compilation)
{
    private readonly INamedTypeSymbol? _customView = compilation.GetTypeByMetadataName("HanumanInstitute.MvvmDialogs.IView");
    private readonly INamedTypeSymbol? _navigationModel = compilation.GetTypeByMetadataName("HanumanInstitute.MvvmDialogs.INavigationHistory");

    // The navigation models of the platform libraries, which map to a navigation layout and window in the app. Uno uses the WinUI library and model.
    internal const string AvaloniaNavigationModel = "HanumanInstitute.MvvmDialogs.Avalonia.Navigation.NavigationManager";
    internal const string WinUINavigationModel = "HanumanInstitute.MvvmDialogs.WinUI.Navigation.NavigationManager";
    internal const string MauiNavigationModel = "HanumanInstitute.MvvmDialogs.Maui.Navigation.NavigationManager";
    private static readonly string[] s_navigationModels = [AvaloniaNavigationModel, WinUINavigationModel, MauiNavigationModel];

    private static readonly DiagnosticDescriptor s_invalidView = new(
        "MVD001",
        "Cannot generate a dialog view factory",
        "Cannot generate a mapping from '{0}' to '{1}' ({2}) because {3}",
        "MvvmDialogs",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor s_conflictingMapping = new(
        "MVD004",
        "Conflicting generated view mappings",
        "View model '{0}' maps to both '{1}' and '{2}' ({3})",
        "MvvmDialogs",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    // Collects default and configured mapping candidates.
    // The type declarations from the consumer compilation.
    // The configured mappings and their diagnostic locations.
    // The app namespace that holds the views of the library's navigation models unless a rule maps them.
    // The model and view search scopes to resolve.
    internal IEnumerable<ViewMappingCandidate>
        FindCandidates(
            IEnumerable<INamedTypeSymbol> localTypes, IReadOnlyList<(ViewLocatorConfiguration.Rule Rule, Location Location)> rules,
            string navigationViewNamespace)
    {
        var seen = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        foreach (var model in localTypes.Where(seen.Add))
        {
            if (IsModel(model))
            {
                yield return new(model, compilation.Assembly, "", GetMetadataName(model), null);
            }
        }

        foreach (var (rule, location) in rules)
        {
            var modelAssembly = FindAssembly(rule.ModelAssembly, location);
            var viewAssembly = FindAssembly(rule.ViewAssembly, location);
            if (modelAssembly is null || viewAssembly is null)
            {
                continue;
            }

            var modelNamespace = FindNamespace(modelAssembly, rule.ModelNamespace, location);
            var viewNamespace = FindNamespace(viewAssembly, rule.ViewNamespace, location);
            if (modelNamespace is null || viewNamespace is null)
            {
                continue;
            }

            foreach (var model in GetTypes(modelNamespace).Where(IsModel))
            {
                context.CancellationToken.ThrowIfCancellationRequested();
                var namespaceName = GetNamespaceName(model.ContainingNamespace);
                var viewPrefix = rule.GetViewPrefix(namespaceName)!;
                var modelTypeName = GetMetadataName(model).Substring(namespaceName.Length + 1);
                yield return new(model, viewAssembly, viewPrefix, modelTypeName, location, rule);
            }
        }

        // A navigation model lives in the library, so its conventional views are in the app, such as MyApp.Views.NavigationManagerView.
        foreach (var name in s_navigationModels)
        {
            if (compilation.GetTypeByMetadataName(name) is { } model && IsModel(model) &&
                !SymbolEqualityComparer.Default.Equals(model.ContainingAssembly, compilation.Assembly) &&
                !rules.Any(x => x.Rule.GetViewPrefix(GetNamespaceName(model.ContainingNamespace)) is not null))
            {
                yield return new(model, compilation.Assembly, navigationViewNamespace + ".", model.MetadataName, null);
            }
        }
    }

    // Recognizes a navigation model, whose root can be a window on platforms that map pages to views.
    internal bool IsNavigationModel(ViewMappingCandidate candidate) =>
        _navigationModel is not null && candidate.Model.AllInterfaces.Contains(_navigationModel, SymbolEqualityComparer.Default);

    // Keeps a platform's own navigation model and drops the other platforms' ones.
    // The platform's navigation model metadata name, or null when the platform has none.
    internal bool BelongsToPlatform(ViewMappingCandidate candidate, string? navigationModel) =>
        !IsNavigationModel(candidate) ||
        (navigationModel is not null && SymbolEqualityComparer.Default.Equals(candidate.Model, compilation.GetTypeByMetadataName(navigationModel)));

    // Resolves the view mappings for one platform and display mode.
    // The model and view search scopes to resolve.
    // The primary framework view type's CLR name.
    // The platform and display-mode label used in diagnostics.
    // True for Avalonia navigation, false for Avalonia desktop, or null for platforms without this distinction.
    // The resolved view symbol for each mapped model.
    internal Dictionary<INamedTypeSymbol, INamedTypeSymbol> Resolve(
        IEnumerable<ViewMappingCandidate> candidates, string frameworkViewName,
        string mode, bool? navigation = null)
    {
        var frameworkView = compilation.GetTypeByMetadataName(frameworkViewName);
        var mappings = new Dictionary<INamedTypeSymbol, INamedTypeSymbol>(SymbolEqualityComparer.Default);
        var configured = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        foreach (var candidate in candidates)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            var model = candidate.Model;
            var location = candidate.Location;
            var viewName = candidate.GetViewName();
            var view = FindView(candidate, viewName, frameworkView);
            if (view is null && navigation is false)
            {
                viewName = candidate.GetViewName(window: true);
                view = FindView(candidate, viewName, frameworkView);
            }
            if (view is null)
            {
                continue;
            }

            var constructor = view.InstanceConstructors.FirstOrDefault(x => x.Parameters.Length == 0);
            if (constructor is not null && HasRestriction(constructor))
            {
                continue;
            }

            var problem = GetFactoryProblem(view, constructor);
            if (problem is null && location is not null &&
                (!IsUnambiguous(model) || !IsUnambiguous(view)))
            {
                problem = "a mapped type name is ambiguous in the app compilation";
            }
            if (problem is not null)
            {
                context.ReportDiagnostic(
                    Diagnostic.Create(
                        s_invalidView,
                        location ?? view.Locations.FirstOrDefault(),
                        GetMetadataName(model),
                        viewName,
                        mode,
                        problem));
                continue;
            }

            if ((location is not null && configured.Add(model)) || !mappings.TryGetValue(model, out var previous))
            {
                mappings[model] = view;
            }
            else if (!SymbolEqualityComparer.Default.Equals(previous, view))
            {
                context.ReportDiagnostic(
                    Diagnostic.Create(
                        s_conflictingMapping,
                        location,
                        GetMetadataName(model),
                        GetMetadataName(previous),
                        viewName,
                        mode));
            }
        }
        return mappings;
    }

    // Finds a view type supported by this platform and display mode.
    private INamedTypeSymbol? FindView(ViewMappingCandidate candidate, string name, INamedTypeSymbol? frameworkView) =>
        candidate.ViewAssembly.GetTypeByMetadataName(name) is { } view &&
        !SymbolEqualityComparer.Default.Equals(candidate.Model, view) &&
        IsView(view, frameworkView) && !IsRestrictedType(view)
            ? view
            : null;

    // Finds a uniquely named assembly available to ordinary C# type references.
    private IAssemblySymbol? FindAssembly(string? name, Location location)
    {
        if (name is null || string.Equals(name, compilation.AssemblyName, StringComparison.OrdinalIgnoreCase))
        {
            return compilation.Assembly;
        }

        var matches = compilation.References
            .Where(x => x.Properties.Aliases.IsDefaultOrEmpty || x.Properties.Aliases.Contains("global"))
            .Select(compilation.GetAssemblyOrModuleSymbol)
            .OfType<IAssemblySymbol>()
            .Where(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase))
            .Distinct<IAssemblySymbol>(SymbolEqualityComparer.Default)
            .Take(2).ToArray();
        if (matches.Length == 1)
        {
            return matches[0];
        }

        ViewMappingConfiguration.ReportError(
            context,
            location,
            $"Expected one assembly named '{name}' among the app's global compilation references");
        return null;
    }

    // Walks only the root named in the rule so dependency assemblies are never scanned globally.
    private INamespaceSymbol? FindNamespace(IAssemblySymbol assembly, string name, Location location)
    {
        INamespaceSymbol? current = assembly.GlobalNamespace;
        foreach (var part in name.Split('.'))
        {
            current = current?.GetNamespaceMembers().FirstOrDefault(x => x.Name == part);
        }
        if (current is null)
        {
            ViewMappingConfiguration.ReportError(context, location, $"Namespace '{name}' was not found in assembly '{assembly.Name}'");
        }
        return current;
    }

    // Enumerates the namespace subtree, including accessible non-generic nested types.
    private static IEnumerable<INamedTypeSymbol> GetTypes(INamespaceOrTypeSymbol scope)
    {
        foreach (var type in scope.GetTypeMembers())
        {
            yield return type;
            foreach (var nested in GetTypes(type))
            {
                yield return nested;
            }
        }
        if (scope is INamespaceSymbol ns)
        {
            foreach (var child in ns.GetNamespaceMembers())
            {
                foreach (var type in GetTypes(child))
                {
                    yield return type;
                }
            }
        }
    }

    // Selects model types that can appear as exact runtime keys in the initializer.
    private bool IsModel(INamedTypeSymbol type) =>
        !type.IsAbstract && !type.IsRefLikeType && CanReference(type) && !IsRestrictedType(type);

    // Confirms a fully qualified name binds to the intended symbol in the app.
    private bool IsUnambiguous(INamedTypeSymbol type) =>
        SymbolEqualityComparer.Default.Equals(type, compilation.GetTypeByMetadataName(GetMetadataName(type)));

    // Recognizes views supported by the platform locator.
    private bool IsView(INamedTypeSymbol view, INamedTypeSymbol? frameworkView)
    {
        return MatchesFrameworkType(frameworkView) ||
               (_customView is not null && view.AllInterfaces.Contains(_customView, SymbolEqualityComparer.Default));

        bool MatchesFrameworkType(INamedTypeSymbol? type) =>
            type is not null && (SymbolEqualityComparer.Default.Equals(view, type) ||
                                 compilation.ClassifyCommonConversion(view, type) is { IsImplicit: true, IsReference: true });
    }

    // Checks that a generated factory can reference and construct the candidate.
    private string? GetFactoryProblem(INamedTypeSymbol view, IMethodSymbol? constructor)
    {
        if (view.IsAbstract || view.IsRefLikeType || !CanReference(view))
        {
            return "the view must be concrete and accessible from generated code";
        }

        if (constructor is not { DeclaredAccessibility: Accessibility.Public })
        {
            return "the view must have a public parameterless constructor";
        }
        if (constructor.GetAttributes().Any(x =>
                x.AttributeClass?.ToDisplayString() == "System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute"))
        {
            return null;
        }

        for (var type = view; type is not null; type = type.BaseType)
        {
            if (type.GetMembers().Any(x => x is IPropertySymbol { IsRequired: true } or IFieldSymbol { IsRequired: true }))
            {
                return "the parameterless constructor must set required members";
            }
        }
        return null;
    }

    // Excludes types the initializer cannot name, including types inside generic or file-local types.
    private bool CanReference(INamedTypeSymbol type)
    {
        if (!compilation.IsSymbolAccessibleWithin(type, compilation.Assembly))
        {
            return false;
        }

        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.Arity > 0 || current.IsFileLocal)
            {
                return false;
            }
        }
        return true;
    }

    // Checks the declaring assembly, module, and containing types as well as the referenced symbol.
    private static bool IsRestrictedType(INamedTypeSymbol type)
    {
        if (HasRestriction(type.ContainingAssembly) || HasRestriction(type.ContainingModule))
        {
            return true;
        }
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (HasRestriction(current))
            {
                return true;
            }
        }
        return false;
    }

    // Skips compiler-diagnosed references so unused views do not introduce errors into the consumer.
    private static bool HasRestriction(ISymbol symbol) =>
        symbol.GetAttributes().Any(attribute => attribute.AttributeClass?.ToDisplayString() is
            "System.ObsoleteAttribute" or "System.Diagnostics.CodeAnalysis.ExperimentalAttribute");

    // Uses the CLR name separators consumed by the runtime naming convention.
    private static string GetMetadataName(INamedTypeSymbol type) =>
        type.ContainingType is { } parent ? GetMetadataName(parent) + "+" + type.MetadataName :
        type.ContainingNamespace is { IsGlobalNamespace: false } ns ? GetNamespaceName(ns) + "." + type.MetadataName :
        type.MetadataName;

    // Joins namespace names without C# keyword escapes.
    private static string GetNamespaceName(INamespaceSymbol symbol) =>
        symbol.ContainingNamespace is { IsGlobalNamespace: false } parent
            ? GetNamespaceName(parent) + "." + symbol.Name
            : symbol.Name;
}
