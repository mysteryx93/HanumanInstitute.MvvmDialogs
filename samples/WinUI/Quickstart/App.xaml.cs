using WinUIQuickstart.ViewModels;
using WinUIQuickstart.Views;

namespace WinUIQuickstart;

public partial class App : Application
{
    public App() => InitializeComponent();

        protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        var locator = new StrongViewLocator();
        locator.RegisterWindow<MainViewModel, MainWindow>();
        locator.Register<AddNameViewModel, AddNameView>();

        var manager = new DialogManager(viewLocator: locator);
        var dialogs = new DialogService(
            manager,
            viewModelFactory: x => x == typeof(AddNameViewModel) ? new AddNameViewModel() : null);
        dialogs.Show(null, new MainViewModel(dialogs));
    }
}
