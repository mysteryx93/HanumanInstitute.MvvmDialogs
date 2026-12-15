using MvvmDialogs.Samples.Workspace.ViewModels;
using WpfWorkspace.Views;

namespace WpfWorkspace;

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
        RegisterWindow<MainViewModel, MainView>();
        Register<DocumentViewModel, DocumentView>();
        Register<PanelAViewModel, PanelAView>();
        Register<PanelBViewModel, PanelBView>();
    }
}
