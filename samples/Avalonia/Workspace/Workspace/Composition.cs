using Avalonia.Controls.ApplicationLifetimes;
using AvaloniaWorkspace.Views;
using HanumanInstitute.MvvmDialogs.Avalonia.MessageBox;
using HanumanInstitute.MvvmDialogs.Avalonia.Navigation;
using MvvmDialogs.Samples.Workspace.ViewModels;

namespace AvaloniaWorkspace;

/// <summary>
/// Registers the dialog service and view models.
/// </summary>
public static class Composition
{
    /// <summary>
    /// Builds the service provider for the workspace demo.
    /// </summary>
    public static ServiceProvider Configure()
    {
        var locator = new StrongViewLocator
        {
            ForceSinglePageNavigation = Application.Current?.ApplicationLifetime is
                                            IClassicDesktopStyleApplicationLifetime { Args: { } args } &&
                                        Array.Exists(args, arg => string.Equals(arg.TrimStart('-'), "navigation", StringComparison.OrdinalIgnoreCase))
        };
        locator.Register<MainViewModel, MainView, MainWindow>();
        var factory = new DialogFactory().AddMessageBox(
            Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime ? MessageBoxMode.Window : MessageBoxMode.Popup);
        var navigationRoot = locator.ForceSinglePageNavigation
            ? new NavigationRootWindow
            {
                Title = "Workspace demo",
                Width = 1100,
                Height = 700
            }
            : null;
        return new ServiceCollection()
            .AddSingleton<IDialogService>(provider => new DialogService(
                new DialogManager(locator, factory, customNavigationRoot: navigationRoot),
                provider.GetService))
            .AddTransient<MainViewModel>()
            .AddTransient<PanelAViewModel>()
            .AddTransient<PanelBViewModel>()
            .AddTransient<DocumentViewModel>()
            .BuildServiceProvider();
    }
}
