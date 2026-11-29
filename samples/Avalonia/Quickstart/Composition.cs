using AvaloniaQuickstart.ViewModels;
using AvaloniaQuickstart.Views;

namespace AvaloniaQuickstart;

/// <summary>
/// Registers the dialog service and view models.
/// </summary>
public static class Composition
{
    /// <summary>
    /// Builds the service provider for the Quickstart.
    /// </summary>
    public static ServiceProvider Configure()
    {
        return new ServiceCollection()
            .AddSingleton<IDialogService>(provider =>
            {
                var locator = new StrongViewLocator();
                locator.RegisterWindow<MainViewModel, MainWindow>();
                locator.RegisterWindow<AddNameViewModel, AddNameWindow>();

                return new DialogService(
                    new DialogManager(viewLocator: locator),
                    viewModelFactory: provider.GetService);
            })
            .AddTransient<MainViewModel>()
            .AddTransient<AddNameViewModel>()
            .BuildServiceProvider();
    }
}
