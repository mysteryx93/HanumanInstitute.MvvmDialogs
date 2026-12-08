namespace HanumanInstitute.MvvmDialogs.FrameworkDialogs;

/// <summary>
/// Represents a filter in an OpenFileDialog or SaveFileDialog.
/// </summary>
public class FileFilter
{
    /// <summary>
    /// Initializes a new instance of the FileFilter class.
    /// </summary>
    /// <param name="name">The display name of the filter.</param>
    /// <param name="extension">The file extension to filter on, excluding the trailing dot.</param>
    public FileFilter(string name, string extension)
    {
        Name = name;
        Extensions = [extension];
    }

    /// <summary>
    /// Initializes a new instance of the FileFilter class.
    /// </summary>
    /// <param name="name">The display name of the filter.</param>
    /// <param name="extensions">The file extensions to filter on, excluding the trailing dots.</param>
    public FileFilter(string name, IReadOnlyList<string> extensions)
    {
        Name = name;
        Extensions = extensions;
    }

    /// <summary>
    /// Gets or sets the display name of the filter.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Finds this filter in a list of choices.
    /// </summary>
    /// <param name="filters">The filters shown by the dialog.</param>
    /// <returns>The index of this instance or the only same-named filter, or -1.</returns>
    public int IndexIn(IList<FileFilter> filters)
    {
        for (var i = 0; i < filters.Count; i++)
        {
            if (ReferenceEquals(filters[i], this))
            {
                return i;
            }
        }

        var nameMatch = -1;
        for (var i = 0; i < filters.Count; i++)
        {
            if (filters[i].Name != Name)
            {
                continue;
            }

            if (nameMatch >= 0)
            {
                return -1;
            }

            nameMatch = i;
        }

        return nameMatch;
    }

    /// <summary>
    /// Gets or sets a list of file extensions matched by the filter, such as "txt" or "*" for all files. A leading dot is optional.
    /// </summary>
    public IReadOnlyList<string>? Extensions { get; set; }

    /// <summary>
    /// Returns a string with all extensions starting with '*.' and separated by specified separator.
    /// ex: "*.BMP;*.JPG;*.GIF"
    /// </summary>
    /// <param name="separator">The separator between extensions.</param>
    /// <returns>A string representation of the extensions.</returns>
    public string? ExtensionsToString(char separator = ';')
    {
        if (Extensions == null)
        {
            return null;
        }

        return string.Join(
            separator.ToString(),
            Extensions.Select(extension =>
            {
                var ext = extension.TrimStart('.');
                return ext.Length == 0 ? "*" : "*." + ext;
            }));
    }

    /// <summary>
    /// Adds a named choice to a native picker and returns its unique display label.
    /// </summary>
    /// <param name="choices">The picker's named choices.</param>
    /// <param name="extensions">The extensions for the choice.</param>
    /// <returns>The unique display label.</returns>
    public string AddPickerChoice(IDictionary<string, IList<string>> choices, IList<string> extensions)
    {
        var label = NameToString(ExtensionsToString());
        var key = label;
        for (var suffix = 2; choices.ContainsKey(key); suffix++)
        {
            key = $"{label} ({suffix})";
        }
        choices.Add(key, extensions);
        return key;
    }

    /// <summary>
    /// Returns a string containing the name plus extensions.
    /// ex: "Image Files (*.BMP;*.JPG;*.GIF)"
    /// </summary>
    /// <remarks>The '.' in extensions is optional. Extensions will automatically be added to the descriptions unless it contains '('. If you do not wish to display extensions, end the name with '()' and it will be trimmed away.</remarks>
    /// <param name="extensions">The extensions to add, calculated with <see cref="ExtensionsToString"/>.</param>
    /// <returns>The name ready for display.</returns>
    public string NameToString(string? extensions)
    {
        var name = Name ?? string.Empty;
        return name.EndsWith("()") ? name.Substring(0, name.Length - 2).TrimEnd() :
            name.Contains("(") || string.IsNullOrEmpty(extensions) ? name :
            $"{name} ({extensions})";
    }
}
