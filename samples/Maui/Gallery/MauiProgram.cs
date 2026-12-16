using CommunityToolkit.Maui;
using HanumanInstitute.MvvmDialogs.Maui.Toolkit;
using MauiGallery.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls.Hosting;
using ReactiveUI.Builder;
using Syncfusion.Maui.Toolkit.Hosting;
#if WINDOWS
using Microsoft.Maui.LifecycleEvents;
#endif

namespace MauiGallery;

/// <summary>
/// Configures the MAUI app and its services.
/// </summary>
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder().UseMauiApp<App>().UseMauiCommunityToolkit().ConfigureSyncfusionToolkit()
            .UseReactiveUI(rx => rx.WithMaui());
#if WINDOWS
        builder.ConfigureLifecycleEvents(events => events.AddWindows(windows =>
            windows.OnWindowCreated(x => x.ExtendsContentIntoTitleBar = false)));
#endif
        builder.Services.AddSingleton<IDialogService>(services =>
        {
            var factory = new DialogFactory();
            // Android document providers can mark unknown script extensions as generic binary files.
            factory.RegisterFileTypes(
                new FileTypeRegistration(
                    "vpy",
                    mimeType: OperatingSystem.IsAndroid() ? "application/octet-stream" : "text/x-vapoursynth",
                    appleType: "org.hanumaninstitute.mvvmdialogs.vapoursynth-script"));
            // Each navigation window shows its pages with a corner Back button and a breadcrumb.
            // App.xaml styles the window through its navigation-window style class.
            // The generator finds NavigationManagerView by name, so it needs no registration.
            // locator.Register<NavigationManager, NavigationManagerView>();
            // MvvmDialogs logs at Debug level; the Debug provider writes to the attached debugger's output.
            var logger = LoggerFactory.Create(x => x.AddDebug().SetMinimumLevel(LogLevel.Debug))
                .CreateLogger<DialogManager>();
            var manager = new DialogManager(
                new GeneratedViewLocator(),
                factory.AddToolkit(),
                logger: logger)
            {
                DefaultPageTransition = new PageTransition { Duration = 200, SlideDistance = 48 }
            };
            return new DialogService(manager, services.GetService);
        });
        builder.Services
            .AddSingleton<IWindowCreator, DialogWindowCreator<MainViewModel>>()
            .AddTransient<MainViewModel>()
            .AddTransient<DialogsTabViewModel>()
            .AddTransient<FileDialogsTabViewModel>()
            .AddTransient<PromptsTabViewModel>()
            .AddTransient<ModalDialogViewModel>()
            .AddTransient<PopupDemoViewModel>()
            .AddTransient<ChildViewModel>();
        return builder.Build();
    }
}
