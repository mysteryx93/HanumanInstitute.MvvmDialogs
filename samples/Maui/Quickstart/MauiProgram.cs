using MauiQuickstart.ViewModels;
using MauiQuickstart.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls.Hosting;

namespace MauiQuickstart;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder().UseMauiApp<App>();
        var locator = new StrongViewLocator();
        locator.Register<MainViewModel, MainView>();
        locator.Register<AddNameViewModel, AddNameView>();
        builder.Services
            .AddSingleton<IDialogService>(services => new DialogService(
                new DialogManager(viewLocator: locator),
                viewModelFactory: services.GetService))
            .AddSingleton<IWindowCreator, DialogWindowCreator<MainViewModel>>()
            .AddTransient<MainViewModel>()
            .AddTransient<AddNameViewModel>();
        return builder.Build();
    }
}
