using System.Threading;
using CommunityToolkit.Maui;
using HanumanInstitute.MvvmDialogs.Maui.Toolkit;
using MauiGallery.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls.Hosting;
using MvvmDialogs.Samples.Maui;
using ReactiveUI.Primitives.Concurrency;
#if WINDOWS
using Microsoft.Maui.LifecycleEvents;
#endif

namespace MauiGallery;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        if (SynchronizationContext.Current is { } uiContext)
        {
            RxSchedulers.MainThreadScheduler = new SynchronizationContextSequencer(uiContext);
        }

        var builder = MauiApp.CreateBuilder().UseMauiApp<App>().UseMauiCommunityToolkit();
        CheckBoxSizing.UseCompactCheckBoxes();
#if WINDOWS
        builder.ConfigureLifecycleEvents(events => events.AddWindows(windows =>
            windows.OnWindowCreated(window => window.ExtendsContentIntoTitleBar = false)));
#endif
        builder.Logging.AddDebug();
        builder.Services.AddSingleton<IDialogService>(services =>
        {
            var factory = new DialogFactory();
            // Android document providers can mark unknown script extensions as generic binary files.
            factory.RegisterFileTypes(
                new FileTypeRegistration(
                    "vpy",
                    mimeType: OperatingSystem.IsAndroid() ? "application/octet-stream" : "text/x-vapoursynth",
                    appleType: "org.hanumaninstitute.mvvmdialogs.vapoursynth-script"));
            var locator = (IViewLocator)Application.Current!.Resources["ViewLocator"];
            var manager = new DialogManager(
                locator,
                factory.AddToolkit(),
                logger: services.GetRequiredService<ILogger<DialogManager>>());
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
