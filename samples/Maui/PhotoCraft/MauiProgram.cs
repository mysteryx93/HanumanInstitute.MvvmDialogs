using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls.Hosting;
using MvvmDialogs.Samples.PhotoCraft;
using ReactiveUI.Builder;
using Syncfusion.Maui.Toolkit.Hosting;

namespace MauiPhotoCraft;

public static class MauiProgram
{
    /// <summary>
    /// Configures the application that creates the PhotoCraft launcher.
    /// </summary>
    /// <returns>The configured MAUI application.</returns>
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder().UseMauiApp<App>().ConfigureSyncfusionToolkit()
            .UseReactiveUI(rx => rx.WithMaui());
        builder.Services
            .AddSingleton<IDialogService>(services => new DialogService(
                new DialogManager(new GeneratedViewLocator()),
                services.GetService))
            .AddSingleton<IWindowCreator, DialogWindowCreator<PhotoCraftWorkspaceViewModel>>()
            .AddTransient<PhotoCraftWorkspaceViewModel>();
        return builder.Build();
    }
}
