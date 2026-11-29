using WpfQuickstart.ViewModels;
using WpfQuickstart.Views;

namespace WpfQuickstart;

/// <summary>
/// Configures view mappings and the dialog service.
/// </summary>
public static class Composition
{
    /// <summary>
    /// Creates the dialog service with the Quickstart view mappings.
    /// </summary>
    public static IDialogService Configure()
    {
        var locator = new StrongViewLocator();
        locator.RegisterWindow<MainViewModel, MainWindow>();
        locator.RegisterWindow<AddNameViewModel, AddNameView>();

        return new DialogService(
            new DialogManager(viewLocator: locator),
            viewModelFactory: type => type == typeof(AddNameViewModel) ? new AddNameViewModel() : null);
    }
}
