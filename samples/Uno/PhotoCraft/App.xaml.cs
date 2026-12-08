using MvvmDialogs.Samples.PhotoCraft;

namespace UnoPhotoCraft;

public partial class App : Application
{
    public App() => InitializeComponent();

        protected override void OnLaunched(LaunchActivatedEventArgs args) =>
        PhotoCraftApplication.Open(new GeneratedViewLocator());
}
