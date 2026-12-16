using System.Linq;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using AvaloniaGallery.Services;
using AvaloniaGallery.ViewModels;
using Microsoft.Extensions.Logging;
using Splat;

namespace AvaloniaGallery;

/// <summary>
/// Registers the app's services and view models, for the app and the designer.
/// </summary>
public static class Composition
{
    // Registers the services on first use, by the app or the designer.
    static Composition()
    {
        var services = AppLocator.GetLocator();
        // App.axaml declares the locator for its data templates; the designer may not load it.
        var locator = Application.Current?.DataTemplates.OfType<GeneratedViewLocator>().FirstOrDefault() ?? new GeneratedViewLocator();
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
                new GalleryPromptFactory(dialogFactory, locator.UseSinglePageNavigation),
                logger)
            {
                DefaultPageTransition = new PageSlide(TimeSpan.FromMilliseconds(180))
                {
                    SlideOutEasing = new CubicEaseIn(),
                    SlideInEasing = new CubicEaseOut()
                }
            },
            services.GetService));
        SplatRegistrations.Register<ModalDialogViewModel>();
        SplatRegistrations.Register<ChildViewModel>();
        SplatRegistrations.Register<PromptViewModel>();
        SplatRegistrations.Register<OverlayViewModel>();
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
