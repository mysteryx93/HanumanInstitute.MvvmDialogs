using Avalonia.Animation;
using Avalonia.Controls.ApplicationLifetimes;
using AvaloniaWorkspace.Views;
using HanumanInstitute.MvvmDialogs.Avalonia.MessageBox;
using MvvmDialogs.Samples.Workspace.ViewModels;

namespace AvaloniaWorkspace;

public static class Composition
{
    public static ServiceProvider Configure()
    {
        var locator = new StrongViewLocator
        {
            ForceSinglePageNavigation = Application.Current?.ApplicationLifetime is
                                            IClassicDesktopStyleApplicationLifetime { Args: { } args } &&
                                        Array.Exists(args, x => string.Equals(x.TrimStart('-'), "navigation", StringComparison.OrdinalIgnoreCase))
        };
        locator.Register<MainViewModel, MainView, MainWindow>();
        var factory = new DialogFactory().AddMessageBox(
            Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime ? MessageBoxMode.Window : MessageBoxMode.Popup);
        return new ServiceCollection()
            .AddSingleton<IDialogService>(provider => new DialogService(
                new DialogManager(locator, factory,
                    navigationTransition: locator.UseSinglePageNavigation ? new PageSlide(TimeSpan.FromMilliseconds(180)) : null),
                provider.GetService))
            .AddTransient<MainViewModel>()
            .AddTransient<PanelAViewModel>()
            .AddTransient<PanelBViewModel>()
            .AddTransient<DocumentViewModel>()
            .BuildServiceProvider();
    }
}
