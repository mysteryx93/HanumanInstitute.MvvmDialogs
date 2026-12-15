using AvaloniaQuickstart.ViewModels;
using AvaloniaQuickstart.Views;
using CommunityToolkit.Mvvm.DependencyInjection;

namespace AvaloniaQuickstart;

public static class Composition
{
    // Registers the services on first use, by the app or the designer.
    static Composition()
    {
        var locator = new StrongViewLocator();
        locator.RegisterWindow<MainViewModel, MainWindow>();
        locator.RegisterWindow<AddNameViewModel, AddNameWindow>();

        Ioc.Default.ConfigureServices(new ServiceCollection()
            .AddSingleton<IDialogService>(services => new DialogService(
                new DialogManager(viewLocator: locator),
                viewModelFactory: services.GetService))
            .AddTransient<MainViewModel>()
            .AddTransient<AddNameViewModel>()
            .BuildServiceProvider());
    }

    /// <summary>
    /// Gets a registered service.
    /// </summary>
    /// <typeparam name="T">The type of service to get.</typeparam>
    /// <param name="configure">Sets values on the service before it is returned.</param>
    /// <returns>The service.</returns>
    /// <exception cref="InvalidOperationException">The type is not registered.</exception>
    public static T Get<T>(Action<T>? configure = null)
        where T : class
    {
        var service = Ioc.Default.GetRequiredService<T>();
        configure?.Invoke(service);
        return service;
    }
}
