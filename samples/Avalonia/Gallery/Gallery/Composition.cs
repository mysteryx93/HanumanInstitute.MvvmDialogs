using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using AvaloniaGallery.Services;
using AvaloniaGallery.ViewModels;
using AvaloniaGallery.Views;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Splat;

namespace AvaloniaGallery;

public static class Composition
{
    public static IDependencyResolver Configure()
    {
        var services = AppLocator.GetLocator();
        var lifetime = Application.Current?.ApplicationLifetime;
        var locator = new GeneratedViewLocator
        {
            ForceSinglePageNavigation = lifetime is IClassicDesktopStyleApplicationLifetime { Args: { } args } &&
                                        Array.Exists(args, x => string.Equals(x.TrimStart('-'), "navigation", StringComparison.OrdinalIgnoreCase))
        };

        services.RegisterLazySingleton(() =>
        {
            if (Design.IsDesignMode)
            {
                return NullLoggerFactory.Instance;
            }

            var factory = LoggerFactory.Create(x => x.AddDebug());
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
                services.GetService<ILogger<DialogManager>>(),
                customNavigationRoot: locator.UseSinglePageNavigation ? new GalleryNavigationHost() : null,
                navigationTransition: new PageSlide(TimeSpan.FromMilliseconds(180))
                {
                    SlideOutEasing = new CubicEaseIn(),
                    SlideInEasing = new CubicEaseOut()
                }),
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
