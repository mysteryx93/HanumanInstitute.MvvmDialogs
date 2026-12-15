using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls.Hosting;
using MvvmDialogs.Samples.Workspace.ViewModels;
using ReactiveUI.Builder;
using Syncfusion.Maui.Toolkit.Hosting;

namespace MauiWorkspace;

public static class MauiProgram
{
    /// <summary>
    /// Builds the application with a dialog-managed workspace.
    /// </summary>
    /// <returns>The configured application.</returns>
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder().UseMauiApp<App>().ConfigureSyncfusionToolkit()
            .UseReactiveUI(rx => rx.WithMaui());
        builder.Services
            .AddSingleton<IDialogService>(provider =>
            {
                // App.xaml declares the locator for its data templates. The application exists once services resolve.
                var locator = Application.Current!.Resources.TryGetValue("ViewLocator", out var resource) ? (ViewLocator)resource : new();
                return new DialogService(new DialogManager(locator), provider.GetService);
            })
            .AddSingleton<IWindowCreator, DialogWindowCreator<MainViewModel>>()
            .AddTransient<MainViewModel>()
            .AddTransient<DocumentViewModel>()
            .AddTransient<PanelAViewModel>()
            .AddTransient<PanelBViewModel>();
        return builder.Build();
    }
}
