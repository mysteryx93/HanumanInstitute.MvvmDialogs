namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Holds the naming rules shared by runtime and generated view lookup.
/// </summary>
public static class DesktopViewNamingConvention
{
    /// <summary>
    /// Gets the conventional view name for a view model.
    /// </summary>
    /// <param name="modelName">The fully qualified view model name.</param>
    /// <returns>The conventional view name.</returns>
    public static string GetViewName(string modelName) => GetDefaultName(modelName, "View");

    /// <summary>
    /// Gets the conventional window name for a view model.
    /// </summary>
    /// <param name="modelName">The fully qualified view model name.</param>
    /// <returns>The conventional window name.</returns>
    public static string GetWindowName(string modelName) => GetDefaultName(modelName, "Window");

    // Translate namespace segments independently of the innermost type name.
    private static string GetDefaultName(string modelName, string suffix)
    {
        var end = modelName.LastIndexOf('.');
        var prefix = end < 0
            ? ""
            : string.Join(
                ".",
                modelName.Substring(0, end).Split('.')
                    .Select(x => x == "ViewModels" ? "Views" : x)) + ".";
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
