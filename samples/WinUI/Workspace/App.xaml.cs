using MvvmDialogs.Samples.Workspace;

namespace WinUIWorkspace;

/// <summary>
/// Starts the workspace for this host.
/// </summary>
public partial class App : Application
{
    /// <summary>
    /// Loads the application's styles.
    /// </summary>
    public App() => InitializeComponent();

        protected override void OnLaunched(LaunchActivatedEventArgs args) => WorkspaceApplication.Open();
}
