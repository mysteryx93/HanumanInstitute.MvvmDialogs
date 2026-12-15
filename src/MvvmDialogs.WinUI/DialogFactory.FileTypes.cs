#if !WINDOWS
using Uno;
#endif

namespace HanumanInstitute.MvvmDialogs.WinUI;

public partial class DialogFactory
{
    /// <summary>
    /// Registers custom picker types during application setup. Each extension accepts a MIME type,
    /// an Apple type identifier, or both. Omitted fields retain their previous values.
    /// Uno registrations apply to all Uno pickers in the process. Windows pickers filter by extension,
    /// so on Windows the entries are only validated.
    /// </summary>
    /// <param name="overrides">Custom entries with or without a leading dot on the extension.</param>
    /// <exception cref="ArgumentException">An entry has no extension, uses a wildcard, or supplies neither type.</exception>
    public void RegisterFileTypes(params ReadOnlySpan<FileTypeRegistration> overrides)
    {
        FileTypeRegistration.Validate(overrides);
#if !WINDOWS
        // Uno checks these dictionaries before its built-in mappings.
        foreach (var registration in overrides)
        {
            var key = "." + registration.NormalizedExtension.ToLowerInvariant();
            if (!string.IsNullOrWhiteSpace(registration.MimeType))
            {
                WinRTFeatureConfiguration.FileTypes.FileTypeToMimeMapping[key] = registration.MimeType;
            }
            if (!string.IsNullOrWhiteSpace(registration.AppleType))
            {
                WinRTFeatureConfiguration.FileTypes.FileTypeToUTTypeMapping[key] = registration.AppleType;
            }
        }
#endif
    }
}
