using Microsoft.Extensions.Logging;
using Splat;
using WpfGallery.ViewModels;

namespace WpfGallery;

/// <summary>
/// Registers the app's services and view models, for the app and the designer.
/// </summary>
public static class Composition
{
    // Registers the services on first use, by the app or the designer.
    static Composition()
    {
        var services = AppLocator.GetLocator();
        // App.xaml declares the locator to share it with XAML; the designer may not load it.
        var locator = (GeneratedViewLocator?)Application.Current?.TryFindResource("ViewLocator") ?? new();
        // MvvmDialogs logs at Debug level; the Debug provider writes to the attached debugger's output.
        var logger = LoggerFactory.Create(x => x.AddDebug().SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Debug))
            .CreateLogger<DialogManager>();
        services.RegisterLazySingleton<IDialogService>(() =>
            new DialogService(new DialogManager(locator, logger: logger), services.GetService));
        SplatRegistrations.Register<MainViewModel>();
        SplatRegistrations.Register<DialogsTabViewModel>();
        SplatRegistrations.Register<FileDialogsTabViewModel>();
        SplatRegistrations.Register<PromptsTabViewModel>();
        SplatRegistrations.Register<ChildViewModel>();
        SplatRegistrations.Register<ModalDialogViewModel>();
        SplatRegistrations.SetupIOC(services);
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
