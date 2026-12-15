using Microsoft.Extensions.DependencyInjection;
using MvvmDialogs.Samples.Workspace.ViewModels;

namespace WpfWorkspace;

public static class Composition
{
    // Registers the services on first use.
    static Composition()
    {
        // App.xaml declares the locator for its data templates.
        var locator = (ViewLocator?)Application.Current?.TryFindResource("ViewLocator") ?? new();
        Services = new ServiceCollection()
            .AddSingleton<IDialogService>(provider => new DialogService(new DialogManager(locator), provider.GetService))
            .AddTransient<MainViewModel>()
            .AddTransient<DocumentViewModel>()
            .AddTransient<PanelAViewModel>()
            .AddTransient<PanelBViewModel>()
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
