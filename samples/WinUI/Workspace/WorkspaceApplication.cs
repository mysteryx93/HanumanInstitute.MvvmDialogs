using System.Threading;
using Microsoft.Extensions.DependencyInjection;
using MvvmDialogs.Samples.Workspace.ViewModels;
using ReactiveUI.Primitives.Concurrency;

namespace MvvmDialogs.Samples.Workspace;

// Composes the WinUI and Uno workspace window.
internal static class WorkspaceApplication
{
    // Registers the workspace and opens the root window.
    internal static void Open()
    {
        if (SynchronizationContext.Current is { } context)
        {
            RxSchedulers.MainThreadScheduler = new SynchronizationContextSequencer(context);
        }
        var locator = new StrongViewLocator();
        locator.RegisterWindow<MainViewModel, MainWindow>();
        var services = new ServiceCollection()
            .AddSingleton<IDialogService>(provider => new DialogService(new DialogManager(locator), provider.GetService))
            .AddTransient<MainViewModel>()
            .AddTransient<DocumentViewModel>()
            .AddTransient<PanelAViewModel>()
            .AddTransient<PanelBViewModel>()
            .BuildServiceProvider();
        var dialogs = services.GetRequiredService<IDialogService>();
        dialogs.Show(null, dialogs.CreateViewModel<MainViewModel>());
    }
}
