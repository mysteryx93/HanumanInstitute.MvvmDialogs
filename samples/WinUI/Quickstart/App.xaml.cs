using MvvmDialogs.Samples.Quickstart.ViewModels;

namespace MvvmDialogs.Samples.Quickstart;

public partial class App : Application
{
    public App() => InitializeComponent();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var dialogs = Composition.Get<IDialogService>();
        dialogs.Show(null, dialogs.CreateViewModel<MainViewModel>());
    }
}
