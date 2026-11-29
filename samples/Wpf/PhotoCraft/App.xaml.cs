using MvvmDialogs.Samples.PhotoCraft;

namespace WpfPhotoCraft;

/// <summary>
/// Registers the launcher window and the external PhotoCraft view.
/// </summary>
public partial class App : Application
{
        protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var locator = new GeneratedViewLocator();
        var dialogs = new DialogService(new DialogManager(locator));
        dialogs.Show(null, new PhotoCraftWorkspaceViewModel(dialogs));
    }
}
