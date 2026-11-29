using MvvmDialogs.Samples.Workspace.ViewModels;

namespace AvaloniaWorkspace;

/// <summary>
/// Supplies the main window's design-time data.
/// </summary>
public static class DesignData
{
    private static readonly ServiceProvider s_services = Composition.Configure();

    /// <summary>
    /// Gets a view model for the previewer.
    /// </summary>
    public static MainViewModel Main => s_services.GetRequiredService<MainViewModel>();

    /// <summary>
    /// Gets a panel model for the previewer.
    /// </summary>
    public static PanelAViewModel PanelA => s_services.GetRequiredService<PanelAViewModel>();

    /// <summary>
    /// Gets a panel B model for the previewer.
    /// </summary>
    public static PanelBViewModel PanelB => s_services.GetRequiredService<PanelBViewModel>();
}
