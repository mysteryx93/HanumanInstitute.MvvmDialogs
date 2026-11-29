using Avalonia.Controls.ApplicationLifetimes;
using AvaloniaGallery.Services;
using AvaloniaGallery.ViewModels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Splat;

namespace AvaloniaGallery;

/// <summary>
/// Registers services and view models for the current application host.
/// </summary>
public static class Composition
{
    /// <summary>
    /// Registers and returns the Gallery services.
    /// </summary>
    public static IDependencyResolver Configure()
    {
        var services = AppLocator.GetLocator();
        var lifetime = Application.Current?.ApplicationLifetime;
        var locator = new GeneratedViewLocator
        {
            ForceSinglePageNavigation = lifetime is IClassicDesktopStyleApplicationLifetime { Args: { } args } &&
                                        Array.Exists(args, arg => string.Equals(arg.TrimStart('-'), "navigation", StringComparison.OrdinalIgnoreCase))
        };

        services.RegisterLazySingleton(() =>
        {
            if (Design.IsDesignMode)
            {
                return NullLoggerFactory.Instance;
            }

            var factory = LoggerFactory.Create(builder => builder.AddDebug());
            if (lifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.Exit += (_, _) => factory.Dispose();
            }
            return factory;
        });
        services.RegisterLazySingleton(() => services.GetService<ILoggerFactory>()!.CreateLogger<DialogManager>());
        var dialogFactory = new DialogFactory();
        // Android document providers can mark unknown script extensions as generic binary files.
        dialogFactory.RegisterFileTypes(
            new FileTypeRegistration(
                "vpy",
                mimeType: OperatingSystem.IsAndroid() ? "application/octet-stream" : "text/x-vapoursynth",
                appleType: "org.hanumaninstitute.mvvmdialogs.vapoursynth-script"));
        services.RegisterLazySingleton<IDialogService>(() => new DialogService(
            new DialogManager(
                locator,
                new GalleryPromptFactory(dialogFactory, locator.UseSinglePageNavigation),
                services.GetService<ILogger<DialogManager>>()),
            services.GetService));
        SplatRegistrations.Register<EntryViewModel>();
        SplatRegistrations.Register<ChildViewModel>();
        SplatRegistrations.Register<PromptViewModel>();
        SplatRegistrations.Register<OverlayViewModel>();
        SplatRegistrations.Register<DialogsTabViewModel>();
        SplatRegistrations.Register<FileDialogsTabViewModel>();
        SplatRegistrations.Register<PromptsTabViewModel>();
        SplatRegistrations.Register<MainViewModel>();
        SplatRegistrations.Register<MainViewModelDesign>();
        SplatRegistrations.SetupIOC(services);
        if (Design.IsDesignMode)
        {
            services.Register<MainViewModel>(() => services.GetService<MainViewModelDesign>()!);
        }
        return services;
    }
}
