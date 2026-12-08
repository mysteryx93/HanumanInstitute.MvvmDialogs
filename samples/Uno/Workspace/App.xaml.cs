using MvvmDialogs.Samples.Workspace;

namespace UnoWorkspace;

public partial class App : Application
{
    public App() => InitializeComponent();

        protected override void OnLaunched(LaunchActivatedEventArgs args) => WorkspaceApplication.Open();
}
