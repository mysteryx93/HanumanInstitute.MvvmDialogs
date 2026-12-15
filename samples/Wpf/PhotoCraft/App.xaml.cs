using MvvmDialogs.Samples.PhotoCraft;

namespace WpfPhotoCraft;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var dialogs = Composition.Get<IDialogService>();
        dialogs.Show(null, dialogs.CreateViewModel<PhotoCraftWorkspaceViewModel>());
    }
}
