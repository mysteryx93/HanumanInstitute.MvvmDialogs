using WpfOokiiFolderPicker.ViewModels;

namespace WpfOokiiFolderPicker;

/// <summary>
/// Configures the custom folder picker and opens the main window.
/// </summary>
public partial class App : Application
{
        protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var factory = new OokiiFolderDialogFactory(new DialogFactory());
        var dialogs = new DialogService(new DialogManager(new ViewLocatorBase(), factory));
        dialogs.Show(null, new MainViewModel(dialogs));
    }
}
