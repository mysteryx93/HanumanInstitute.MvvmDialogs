namespace HanumanInstitute.MvvmDialogs.Avalonia;

/// <summary>
/// Exposes single-page navigation settings for an Avalonia <see cref="IViewLocator"/>.
/// </summary>
public interface IViewLocatorNavigation
{
    /// <summary>
    /// Gets or sets whether to enable single-page navigation regardless of the application lifetime.
    /// Setting this to true can allow running in single-page mode on desktop.
    /// Set it before creating the dialog manager, which reads the display mode once.
    /// </summary>
    bool ForceSinglePageNavigation { get; set; }

    /// <summary>
    /// Gets whether the locator resolves views for single-page navigation.
    /// </summary>
    bool UseSinglePageNavigation { get; }
}
