namespace AvaloniaGallery.Services;

/// <summary>
/// Captures the presentation selected when the message box was requested.
/// </summary>
public class GalleryMessageBoxSettings(string presentation) : MessageBoxSettings
{
    // Presentation to use when the queued request runs.
    internal string Presentation { get; } = presentation;
}
