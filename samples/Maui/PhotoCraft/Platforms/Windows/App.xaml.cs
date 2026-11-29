namespace MauiPhotoCraft.WinUI;

/// <summary>
/// Starts MAUI on the Windows desktop host.
/// </summary>
public partial class App : MauiWinUIApplication
{
    /// <summary>
    /// Loads the Windows host resources.
    /// </summary>
    public App() => InitializeComponent();

        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
