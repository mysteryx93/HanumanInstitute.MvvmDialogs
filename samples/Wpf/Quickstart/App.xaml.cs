using WpfQuickstart.ViewModels;

namespace WpfQuickstart;

public partial class App : Application
{
        protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var dialogs = Composition.Configure();
        dialogs.Show(null, new MainViewModel(dialogs));
    }
}
