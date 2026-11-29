using System.Threading;
using MauiWorkspace.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls.Hosting;
using MvvmDialogs.Samples.Maui;
using MvvmDialogs.Samples.Workspace.ViewModels;
using ReactiveUI.Primitives.Concurrency;

namespace MauiWorkspace;

/// <summary>
/// Composes the MAUI document and tool workspace.
/// </summary>
public static class MauiProgram
{
    /// <summary>
    /// Builds the application with a dialog-managed workspace.
    /// </summary>
    /// <returns>The configured application.</returns>
    public static MauiApp CreateMauiApp()
    {
        if (SynchronizationContext.Current is { } context)
        {
            RxSchedulers.MainThreadScheduler = new SynchronizationContextSequencer(context);
        }
        var builder = MauiApp.CreateBuilder().UseMauiApp<App>();
        CheckBoxSizing.UseCompactCheckBoxes();
        var locator = new StrongViewLocator();
        locator.Register<MainViewModel, WorkspaceView>();
        builder.Services
            .AddSingleton<IDialogService>(provider => new DialogService(new DialogManager(locator), provider.GetService))
            .AddSingleton<IWindowCreator, DialogWindowCreator<MainViewModel>>()
            .AddTransient<MainViewModel>()
            .AddTransient<DocumentViewModel>()
            .AddTransient<PanelAViewModel>()
            .AddTransient<PanelBViewModel>();
        return builder.Build();
    }
}
