using System.Linq;
using Avalonia.Animation;
using Avalonia.Controls.ApplicationLifetimes;
using HanumanInstitute.MvvmDialogs.Avalonia.MessageBox;
using MvvmDialogs.Samples.Workspace.ViewModels;

namespace AvaloniaWorkspace;

public static class Composition
{
    // Registers the services on first use, by the app or the designer.
    static Composition()
    {
        // App.axaml declares the locator for its data templates; the designer may not load it.
        var locator = Application.Current?.DataTemplates.OfType<ViewLocator>().FirstOrDefault() ?? new ViewLocator();
        var factory = new DialogFactory().AddMessageBox(
            Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime ? MessageBoxMode.Window : MessageBoxMode.Popup);
        Services = new ServiceCollection()
            .AddSingleton<IDialogService>(provider => new DialogService(
                new DialogManager(locator, factory)
                {
                    DefaultPageTransition = locator.UseSinglePageNavigation ? new PageSlide(TimeSpan.FromMilliseconds(180)) : null
                },
                provider.GetService))
            .AddTransient<MainViewModel>()
            .AddTransient<PanelAViewModel>()
            .AddTransient<PanelBViewModel>()
            .AddTransient<DocumentViewModel>()
            .BuildServiceProvider();
    }

    /// <summary>
    /// Gets the services, to dispose them on exit.
    /// </summary>
    public static ServiceProvider Services { get; }

    /// <summary>
    /// Gets a registered service.
    /// </summary>
    /// <typeparam name="T">The type of service to get.</typeparam>
    /// <param name="configure">Sets values on the service before it is returned.</param>
    /// <returns>The service.</returns>
    /// <exception cref="InvalidOperationException">The type is not registered.</exception>
    public static T Get<T>(Action<T>? configure = null)
        where T : notnull
    {
        var service = Services.GetRequiredService<T>();
        configure?.Invoke(service);
        return service;
    }
}
