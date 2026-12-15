using Splat;

namespace MvvmDialogs.Samples.PhotoCraft;

public static class Composition
{
    // Registers the services on first use.
    static Composition()
    {
        var services = AppLocator.GetLocator();
        var locator = new GeneratedViewLocator();
        // The window that hosts the launcher sets its title and size.
        // The generator finds Views/NavigationManagerWindow by its name, so it needs no registration:
        // locator.RegisterWindow<NavigationManager, NavigationManagerWindow>();
        services.RegisterLazySingleton<IDialogService>(() => new DialogService(
            new DialogManager(locator),
            services.GetService));
        services.Register(() => new PhotoCraftWorkspaceViewModel(Get<IDialogService>()));
    }

    /// <summary>
    /// Gets a registered service.
    /// </summary>
    /// <typeparam name="T">The type of service to get.</typeparam>
    /// <param name="configure">Sets values on the service before it is returned.</param>
    /// <returns>The service.</returns>
    /// <exception cref="InvalidOperationException">The type is not registered.</exception>
    public static T Get<T>(Action<T>? configure = null)
    {
        var service = AppLocator.GetService<T>() ?? throw new InvalidOperationException($"{typeof(T).Name} is not registered.");
        configure?.Invoke(service);
        return service;
    }
}
