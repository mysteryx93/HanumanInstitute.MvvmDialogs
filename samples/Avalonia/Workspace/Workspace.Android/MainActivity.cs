namespace AvaloniaWorkspace.Android;

/// <summary>
/// Hosts the single-page gallery and forwards Android Back through Avalonia.
/// </summary>
[Activity(
    Label = "MvvmDialogs Workspace",
    Theme = "@style/DockPanelTheme",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity;
