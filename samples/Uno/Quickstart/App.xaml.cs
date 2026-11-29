using UnoQuickstart.ViewModels;
using UnoQuickstart.Views;

namespace UnoQuickstart;

/// <summary>
/// Registers the application window and configures the name dialog.
/// </summary>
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
            viewModelFactory: type => type == typeof(AddNameViewModel) ? new AddNameViewModel() : null);
        dialogs.Show(null, new MainViewModel(dialogs));
    }
}
