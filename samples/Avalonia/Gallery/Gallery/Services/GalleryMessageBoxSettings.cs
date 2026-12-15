namespace AvaloniaGallery.Services;

/// <summary>
/// Captures the presentation selected when the message box was requested.
/// </summary>
public class GalleryMessageBoxSettings(string presentation) : MessageBoxSettings
{
    /// <summary>
    /// Presentation to use when the queued request runs.
    /// </summary>
    public string Presentation { get; } = presentation;
}
