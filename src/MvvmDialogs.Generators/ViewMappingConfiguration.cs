using System.IO;

namespace HanumanInstitute.MvvmDialogs.Generators;

// Reads view locator rules from compiler inputs and reports errors at their source.
internal static class ViewMappingConfiguration
{
    private static readonly DiagnosticDescriptor s_invalidConfiguration = new(
        "MVD003",
        "Invalid view mapping configuration",
        "{0}",
        "MvvmDialogs",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    // Identifies additional files that contain view locator rules.
    // The compiler input to inspect.
    // True if the input has the view locator configuration filename.
    internal static bool IsMappingFile(AdditionalText file) =>
        string.Equals(Path.GetFileName(file.Path), ViewLocatorConfiguration.FileName, StringComparison.OrdinalIgnoreCase);

    // Reads namespace rules and keeps their locations for generator diagnostics.
    // The generator context used to report diagnostics.
    // The view locator configuration inputs.
    // Valid rules and their source locations.
    internal static IEnumerable<(ViewLocatorConfiguration.Rule Rule, Location Location)> Read(
        SourceProductionContext context,
        IEnumerable<AdditionalText> files)
    {
        foreach (var file in files.OrderBy(file => file.Path, StringComparer.Ordinal))
        {
            var location = Location.Create(file.Path, default, default);
            var text = file.GetText(context.CancellationToken);
            if (text is null)
            {
                ReportError(context, location, "The view locator file could not be read");
                continue;
            }

            var errors = new List<string>();
            var rules = ViewLocatorConfiguration.Read(text.ToString(), errors, context.CancellationToken);
            foreach (var error in errors)
            {
                ReportError(context, location, error);
            }
            foreach (var rule in rules)
            {
                yield return (rule, location);
            }
        }
    }

    // Reports a configuration error at its source file.
    // The generator context that receives the diagnostic.
    // The source location of the invalid configuration.
    // The configuration error message.
    internal static void ReportError(SourceProductionContext context, Location location, string message) =>
        context.ReportDiagnostic(Diagnostic.Create(s_invalidConfiguration, location, message));
}
