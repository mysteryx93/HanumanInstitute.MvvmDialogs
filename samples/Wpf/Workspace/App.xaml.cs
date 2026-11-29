using Microsoft.Extensions.DependencyInjection;
using MvvmDialogs.Samples.Workspace.ViewModels;
using ReactiveUI.Builder;
using WpfWorkspace.Views;

namespace WpfWorkspace;

/// <summary>
/// Opens the WPF workspace through the dialog service.
/// </summary>
public partial class App : Application
{
        protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        RxAppBuilder.CreateReactiveUIBuilder().WithWpf().BuildApp();
        var locator = new StrongViewLocator();
        locator.RegisterWindow<MainViewModel, MainWindow>();
        var services = new ServiceCollection()
            .AddSingleton<IDialogService>(provider => new DialogService(new DialogManager(locator), provider.GetService))
            .AddTransient<MainViewModel>()
            .AddTransient<DocumentViewModel>()
            .AddTransient<PanelAViewModel>()
            .AddTransient<PanelBViewModel>()
            .BuildServiceProvider();
        Exit += (_, _) => services.Dispose();
        var dialogs = services.GetRequiredService<IDialogService>();
        dialogs.Show(null, dialogs.CreateViewModel<MainViewModel>());
    }
}
