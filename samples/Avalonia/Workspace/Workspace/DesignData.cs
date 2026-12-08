using MvvmDialogs.Samples.Workspace.ViewModels;

namespace AvaloniaWorkspace;

public static class DesignData
{
    private static readonly ServiceProvider s_services = Composition.Configure();

    public static MainViewModel Main => s_services.GetRequiredService<MainViewModel>();

    public static PanelAViewModel PanelA => s_services.GetRequiredService<PanelAViewModel>();

    public static PanelBViewModel PanelB => s_services.GetRequiredService<PanelBViewModel>();
}
