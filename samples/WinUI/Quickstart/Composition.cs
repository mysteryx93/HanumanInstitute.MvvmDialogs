using CommunityToolkit.Mvvm.DependencyInjection;
using HanumanInstitute.MvvmDialogs.WinUI.Navigation;
using Microsoft.Extensions.DependencyInjection;
using MvvmDialogs.Samples.Quickstart.ViewModels;
using MvvmDialogs.Samples.Quickstart.Views;

namespace MvvmDialogs.Samples.Quickstart;

public static class Composition
{
    // Registers the services on first use.
    static Composition()
    {
        var locator = new StrongViewLocator();
        locator.Register<MainViewModel, MainView>();
        // The window that hosts the pages, with its title and size.
        locator.RegisterWindow<NavigationManager, NavigationManagerWindow>();
        locator.Register<AddNameViewModel, AddNameView>();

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
