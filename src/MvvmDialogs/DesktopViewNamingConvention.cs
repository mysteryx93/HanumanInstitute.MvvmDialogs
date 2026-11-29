namespace HanumanInstitute.MvvmDialogs;

// Holds the naming rules shared by runtime and generated lookup.
internal static class DesktopViewNamingConvention
{
    // Gets the default view name with conventional namespace and type suffix.
    // The fully qualified CLR name of the view model.
    // The conventional view type name.
    internal static string GetViewName(string modelName) => GetDefaultName(modelName, "View");

    // Gets the default Avalonia desktop fallback.
    // The fully qualified CLR name of the view model.
    // The conventional view type name.
    internal static string GetWindowName(string modelName) => GetDefaultName(modelName, "Window");

    // Translate namespace segments independently of the innermost type name.
    private static string GetDefaultName(string modelName, string suffix)
    {
        var end = modelName.LastIndexOf('.');
        var prefix = end < 0
            ? ""
            : string.Join(
                ".",
                modelName.Substring(0, end).Split('.')
                    .Select(segment => segment == "ViewModels" ? "Views" : segment)) + ".";
        return prefix + ReplaceSuffix(modelName.Substring(end + 1), "ViewModel", suffix);
    }

    // Replaces a terminal suffix once, preserving declaring type names.
    // The CLR type name relative to its namespace.
    // The terminal suffix to match.
    // The replacement suffix.
    // The type name with its terminal suffix replaced, when present.
    internal static string ReplaceSuffix(string name, string from, string to) =>
        name.EndsWith(from, StringComparison.Ordinal) && name.Length - from.Length > name.LastIndexOf('+')
            ? name.Substring(0, name.Length - from.Length) + to
            : name;
}
