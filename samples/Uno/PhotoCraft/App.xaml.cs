using MvvmDialogs.Samples.PhotoCraft;

namespace UnoPhotoCraft;

/// <summary>
/// Starts the PhotoCraft launcher on Uno desktop.
/// </summary>
public partial class App : Application
{
    /// <summary>
    /// Loads the application's control resources.
    /// </summary>
    public App() => InitializeComponent();

        protected override void OnLaunched(LaunchActivatedEventArgs args) =>
        PhotoCraftApplication.Open(new GeneratedViewLocator());
}
