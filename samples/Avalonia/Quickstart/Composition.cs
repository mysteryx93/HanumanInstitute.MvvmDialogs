using AvaloniaQuickstart.ViewModels;
using AvaloniaQuickstart.Views;

namespace AvaloniaQuickstart;

public static class Composition
{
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
