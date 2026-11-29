using System.Runtime.Serialization.Json;
using System.Xml;
using System.Xml.Linq;

namespace HanumanInstitute.MvvmDialogs;

// Reads the namespace rules shared by runtime and generated view lookup.
internal static class ViewLocatorConfiguration
{
    // Names the compiler input file and the runtime manifest resource.
    internal const string FileName = "ViewLocator.json";

    // Reads valid rules and collects messages for invalid entries.
    // The JSON document text.
    // The collection that receives configuration errors.
    // Cancels rule parsing.
    // The valid mapping rules.
    internal static IReadOnlyList<Rule> Read(
        string text,
        ICollection<string> errors,
        System.Threading.CancellationToken cancellationToken = default)
    {
        XElement? root;
        try
        {
            using var reader = JsonReaderWriterFactory.CreateJsonReader(System.Text.Encoding.UTF8.GetBytes(text), XmlDictionaryReaderQuotas.Max);
            root = reader.MoveToContent() == XmlNodeType.Element ? XDocument.Load(reader).Root : null;
        }
        catch (XmlException)
        {
            errors.Add("The view locator file must contain valid JSON");
            return Array.Empty<Rule>();
        }

        if (root is null || (string?)root.Attribute("type") != "array")
        {
            errors.Add("The view locator file must contain an array of mapping objects");
            return Array.Empty<Rule>();
        }

        var rules = new List<Rule>();
        var index = 0;
        foreach (var item in root.Elements())
        {
            cancellationToken.ThrowIfCancellationRequested();
            index++;
            var rule = ParseRule(item);
            if (rule is null)
            {
                errors.Add(
                    $"Mapping {index} requires viewNamespace and viewModelNamespace " +
                    "with optional viewAssembly, viewModelAssembly, suffixViewModel, suffixView and suffixWindow");
            }
            else
            {
                rules.Add(rule);
            }
        }
        return rules;
    }

    // Validates the member names and types before reading their values.
    private static Rule? ParseRule(XElement item)
    {
        if ((string?)item.Attribute("type") != "object")
        {
            return null;
        }

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var field in item.Elements())
        {
            var name = field.Name.LocalName;
            if (name is not ("viewNamespace" or "viewModelNamespace" or "viewAssembly" or "viewModelAssembly" or
                    "suffixViewModel" or "suffixView" or "suffixWindow") ||
                (string?)field.Attribute("type") != "string" || (string.IsNullOrWhiteSpace(field.Value) &&
                                                                 !(field.Value.Length == 0 && name is "suffixView" or "suffixWindow")) || values.ContainsKey(name))
            {
                return null;
            }
            values.Add(name, field.Value.Trim());
        }

        values.TryGetValue("viewAssembly", out var viewAssembly);
        values.TryGetValue("viewModelAssembly", out var modelAssembly);
        values.TryGetValue("suffixViewModel", out var suffixViewModel);
        values.TryGetValue("suffixView", out var suffixView);
        values.TryGetValue("suffixWindow", out var suffixWindow);
        return values.TryGetValue("viewNamespace", out var viewNamespace) &&
               values.TryGetValue("viewModelNamespace", out var modelNamespace)
            ? new(
                viewAssembly,
                viewNamespace,
                modelAssembly,
                modelNamespace,
                suffixViewModel ?? "ViewModel",
                suffixView ?? "View",
                suffixWindow ?? "Window")
            : null;
    }

    // Identifies namespace roots in the view and view model assemblies.
    // The view assembly name, or null for the configuration assembly.
    // The namespace root for views.
    // The view model assembly name, or null for the configuration assembly.
    // The namespace root for view models.
    // The terminal suffix to match on the model type name.
    // The suffix to substitute for the standard view.
    // The suffix to substitute for the Avalonia desktop fallback.
    internal class Rule(
        string? viewAssembly,
        string viewNamespace,
        string? modelAssembly,
        string modelNamespace,
        string suffixViewModel,
        string suffixView,
        string suffixWindow)
    {
        // Applies the configured suffix to the model type name.
        // The model type name relative to its namespace.
        // Whether to use the Avalonia desktop suffix.
        // The view type name relative to its namespace.
        internal string GetViewName(string modelName, bool window = false) =>
            DesktopViewNamingConvention.ReplaceSuffix(modelName, suffixViewModel, window ? suffixWindow : suffixView);

        // Names the view assembly, with the configuration assembly as the default.
        internal string? ViewAssembly { get; } = viewAssembly;

        // Names the root namespace of a group of views.
        internal string ViewNamespace { get; } = viewNamespace;

        // Names the model assembly, with the configuration assembly as the default.
        internal string? ModelAssembly { get; } = modelAssembly;

        // Names the root namespace of a group of view models.
        internal string ModelNamespace { get; } = modelNamespace;

        // Replaces the model namespace root while preserving its subnamespace.
        // The full namespace of the view model.
        // The corresponding view namespace prefix, or null when the rule does not match.
        internal string? GetViewPrefix(string modelNamespace) =>
            modelNamespace == ModelNamespace || modelNamespace.StartsWith(ModelNamespace + ".", StringComparison.Ordinal)
                ? ViewNamespace + modelNamespace.Substring(ModelNamespace.Length) + "."
                : null;
    }
}
