#if ANDROID || IOS || MACCATALYST
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;

namespace HanumanInstitute.MvvmDialogs.Maui.Api;

/// <summary>
/// Presents the platform's writable destination picker.
/// </summary>
internal static partial class NativeSavePicker
{
    /// <summary>
    /// Gets the initial filename, applying the suggested filter or default extension when needed.
    /// </summary>
    /// <param name="settings">The save dialog settings.</param>
    /// <returns>The initial filename.</returns>
    /// <exception cref="ArgumentException">The suggested name or extension contains a path separator or invalid character.</exception>
    internal static string GetSuggestedName(SaveFileDialogSettings settings)
    {
        var name = string.IsNullOrWhiteSpace(settings.SuggestedFileName) ? "document" : settings.SuggestedFileName;
        var extension = settings.SuggestedFileType?.Extensions?.FirstOrDefault(value => value != "*") ?? settings.DefaultExtension;
        name = WithExtension(name, extension);
        return IsFileName(name) ? name : throw new ArgumentException("The suggested name must be a single filename.", nameof(settings));
    }

    // Accepts one filename component before it is passed to a provider.
    private static bool IsFileName(string name) =>
        !string.IsNullOrWhiteSpace(name) && name is not ("." or "..") && name.IndexOfAny(['/', '\\', '\0']) < 0;

    // Preserves any extension already supplied in the filename.
    private static string WithExtension(string name, string? extension) =>
        !System.IO.Path.HasExtension(name) && !string.IsNullOrWhiteSpace(extension)
            ? name.TrimEnd('.') + "." + extension.TrimStart('.')
            : name;
}
#endif
