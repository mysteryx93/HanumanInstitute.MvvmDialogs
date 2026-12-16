using Microsoft.Extensions.Logging;
using MvvmDialogs.Samples.ViewModels;
using Splat;

namespace MvvmDialogs.Samples;

/// <summary>
/// Registers the Gallery's runtime services and view models.
/// </summary>
public static class Composition
{
    // Registers services when the runtime first resolves a dependency.
    static Composition()
    {
        var services = AppLocator.GetLocator();
        var locator = new GeneratedViewLocator();
        // Each gallery window hosts the layout with the corner Back button and the history, and the window sets its title and size.
        // The generator finds Views/NavigationManagerView and Views/NavigationManagerWindow by their names, so they need no registration:
        // locator.Register<NavigationManager, NavigationManagerView, NavigationManagerWindow>();
        var dialogFactory = new DialogFactory();
        // Android document providers can mark unknown script extensions as generic binary files.
        dialogFactory.RegisterFileTypes(
            new FileTypeRegistration(
                "vpy",
                mimeType: OperatingSystem.IsAndroid() ? "application/octet-stream" : "text/x-vapoursynth",
                appleType: "org.hanumaninstitute.mvvmdialogs.vapoursynth-script"));
        // MvvmDialogs logs at Debug level; the Debug provider writes to the attached debugger's output.
        var logger = LoggerFactory.Create(x => x.AddDebug().SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Debug))
            .CreateLogger<DialogManager>();
        services.RegisterLazySingleton<IDialogService>(() => new DialogService(
            new DialogManager(
                locator,
                dialogFactory,
                logger)
            {
                DefaultPageTransition = new PageTransition { Duration = 200, SlideDistance = 48 }
            },
            services.GetService));
        SplatRegistrations.Register<ModalDialogViewModel>();
        SplatRegistrations.Register<ChildViewModel>();
        SplatRegistrations.Register<DialogsTabViewModel>();
        SplatRegistrations.Register<FileDialogsTabViewModel>();
        SplatRegistrations.Register<PromptsTabViewModel>();
        SplatRegistrations.Register<MainViewModel>();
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
