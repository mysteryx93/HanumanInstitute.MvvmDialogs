#if ANDROID || IOS || MACCATALYST
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;

namespace HanumanInstitute.MvvmDialogs.Maui.Api;

// Presents the platform's writable destination picker.
internal static partial class NativeSavePicker
{
    // Gets the initial filename, applying the suggested filter or default extension when needed.
    // The save dialog settings.
    // The initial filename.
    // The suggested name or extension contains a path separator or invalid character.
    internal static string GetSuggestedName(SaveFileDialogSettings settings)
    {
        var name = string.IsNullOrWhiteSpace(settings.SuggestedFileName) ? "document" : settings.SuggestedFileName;
        var extension = settings.SuggestedFileType?.Extensions?.FirstOrDefault(x => x != "*") ?? settings.DefaultExtension;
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
