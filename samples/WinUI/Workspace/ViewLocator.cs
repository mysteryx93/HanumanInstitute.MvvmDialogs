using HanumanInstitute.MvvmDialogs.WinUI.Navigation;
using MvvmDialogs.Samples.Workspace.ViewModels;
using MvvmDialogs.Samples.Workspace.Views;

namespace MvvmDialogs.Samples.Workspace;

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
        Register<MainViewModel, MainView>();
        Register<DocumentViewModel, DocumentView>();
        Register<PanelAViewModel, PanelAView>();
        Register<PanelBViewModel, PanelBView>();
        // The window that hosts the pages, with its title and size.
        RegisterWindow<NavigationManager, NavigationManagerWindow>();
    }
}
