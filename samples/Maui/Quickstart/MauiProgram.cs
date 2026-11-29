using MauiQuickstart.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Controls.Hosting;

namespace MauiQuickstart;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder().UseMauiApp<App>();
        builder.Logging.AddDebug();
        builder.Services
            .AddSingleton<IDialogService>(services => new DialogService(
                new DialogManager(new GeneratedViewLocator(), logger: services.GetRequiredService<ILogger<DialogManager>>()),
                services.GetService))
            .AddSingleton<IWindowCreator, DialogWindowCreator<MainViewModel>>()
            .AddTransient<MainViewModel>()
            .AddTransient<AddNameViewModel>();
        return builder.Build();
    }
}
