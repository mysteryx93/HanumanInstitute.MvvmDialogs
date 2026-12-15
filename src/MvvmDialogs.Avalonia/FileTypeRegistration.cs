#if MVVMDIALOGS_MAUI
namespace HanumanInstitute.MvvmDialogs.Maui;
#elif MVVMDIALOGS_WINUI
namespace HanumanInstitute.MvvmDialogs.WinUI;
#else
namespace HanumanInstitute.MvvmDialogs.Avalonia;
#endif

/// <summary>
/// Specifies custom native picker types for one file extension.
/// </summary>
/// <param name="extension">The extension, with or without a leading dot.</param>
/// <param name="mimeType">The MIME override, or null to retain the current mapping.</param>
/// <param name="appleType">The Apple type override, or null to retain the current mapping.</param>
public readonly struct FileTypeRegistration(string extension, string? mimeType = null, string? appleType = null)
{
    /// <summary>
    /// Gets the file extension being registered.
    /// </summary>
    public string Extension { get; } = extension;

    // Gets the extension without surrounding whitespace or leading dots.
    internal string NormalizedExtension => Extension?.Trim().TrimStart('.') ?? "";

    /// <summary>
    /// Gets the supplied MIME type.
    /// </summary>
    public string? MimeType { get; } = mimeType;

    /// <summary>
    /// Gets the supplied Apple type identifier.
    /// </summary>
    public string? AppleType { get; } = appleType;

    // Validates the whole batch before a factory applies any registrations.
    // A registration has an invalid extension or no native type.
    internal static void Validate(ReadOnlySpan<FileTypeRegistration> overrides)
    {
        foreach (var registration in overrides)
        {
            if (registration.NormalizedExtension is "" or "*" ||
                (string.IsNullOrWhiteSpace(registration.MimeType) && string.IsNullOrWhiteSpace(registration.AppleType)))
            {
                throw new ArgumentException("Supply a file extension and at least one native type.", nameof(overrides));
            }
        }
    }
}
