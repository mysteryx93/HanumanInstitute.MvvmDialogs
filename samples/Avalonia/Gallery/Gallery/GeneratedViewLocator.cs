namespace AvaloniaGallery;

/// <summary>
/// Maps view models to views. The source generator registers the views it finds.
/// </summary>
public partial class GeneratedViewLocator
{
    public GeneratedViewLocator()
    {
        // "--navigation" runs the desktop gallery in single-page navigation mode. It must be set before the dialog manager is created.
        ForceSinglePageNavigation = Array.Exists(Environment.GetCommandLineArgs(),
            x => string.Equals(x.TrimStart('-'), "navigation", StringComparison.OrdinalIgnoreCase));
        // Each navigation window shows its pages with a corner Back button and a breadcrumb.
        // The generator finds Views/NavigationManagerView by its name, so it needs no registration:
        // Register<NavigationManager, NavigationManagerView>();
    }
}
