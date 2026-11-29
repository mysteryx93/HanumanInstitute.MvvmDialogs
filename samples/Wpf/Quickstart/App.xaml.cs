using WpfQuickstart.ViewModels;

namespace WpfQuickstart;

/// <summary>
/// Composes the quickstart's main window and dialog service.
/// </summary>
public partial class App : Application
{
        protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var dialogs = Composition.Configure();
        dialogs.Show(null, new MainViewModel(dialogs));
    }
}
