using WpfQuickstart.ViewModels;
using WpfQuickstart.Views;

namespace WpfQuickstart;

public static class Composition
{
    public static IDialogService Configure()
    {
        var locator = new StrongViewLocator();
        locator.RegisterWindow<MainViewModel, MainWindow>();
        locator.RegisterWindow<AddNameViewModel, AddNameView>();

        return new DialogService(
            new DialogManager(viewLocator: locator),
            viewModelFactory: x => x == typeof(AddNameViewModel) ? new AddNameViewModel() : null);
    }
}
