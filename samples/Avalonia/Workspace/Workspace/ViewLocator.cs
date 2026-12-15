using AvaloniaWorkspace.Views;
using MvvmDialogs.Samples.Workspace.ViewModels;

namespace AvaloniaWorkspace;

/// <summary>
/// Maps the workspace's view models to their views, for dialogs and for data templates.
/// </summary>
public class ViewLocator : StrongViewLocator
{
    /// <summary>
    /// Registers the workspace views.
    /// </summary>
    public ViewLocator()
    {
        // "--navigation" runs the desktop workspace in single-page navigation mode. It must be set before the dialog manager is created.
        ForceSinglePageNavigation = Array.Exists(Environment.GetCommandLineArgs(),
            x => string.Equals(x.TrimStart('-'), "navigation", StringComparison.OrdinalIgnoreCase));
        Register<MainViewModel, MainView, MainWindow>();
        Register<DocumentViewModel, DocumentTabView>();
        Register<PanelAViewModel, PanelAView>();
        Register<PanelBViewModel, PanelBView>();
    }
}
