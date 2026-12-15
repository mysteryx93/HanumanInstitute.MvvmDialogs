using System;
using CommunityToolkit.Mvvm.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using WpfOokiiFolderPicker.ViewModels;

namespace WpfOokiiFolderPicker;

public static class Composition
{
    // Registers the services on first use, by the app or the designer.
    static Composition()
    {
        Ioc.Default.ConfigureServices(new ServiceCollection()
            .AddSingleton<IDialogService>(services => new DialogService(
                new DialogManager(new ViewLocatorBase(), new OokiiFolderDialogFactory(new DialogFactory())),
                viewModelFactory: services.GetService))
            .AddTransient<MainViewModel>()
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
