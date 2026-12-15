using MvvmDialogs.Samples.Workspace.ViewModels;

namespace AvaloniaWorkspace;

/// <summary>
/// Provides the view models shown by the designer.
/// </summary>
public static class DesignData
{
    // The view models as they are.
    public static MainViewModel Main => Composition.Get<MainViewModel>();

    public static PanelAViewModel PanelA => Composition.Get<PanelAViewModel>();

    public static PanelBViewModel PanelB => Composition.Get<PanelBViewModel>();
}
