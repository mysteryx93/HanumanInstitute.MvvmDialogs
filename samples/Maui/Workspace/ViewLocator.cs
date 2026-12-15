using MauiWorkspace.Views;
using MvvmDialogs.Samples.Workspace.ViewModels;

namespace MauiWorkspace;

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
    }
}
