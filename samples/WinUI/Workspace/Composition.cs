using Microsoft.Extensions.DependencyInjection;
using MvvmDialogs.Samples.Workspace.ViewModels;

namespace MvvmDialogs.Samples.Workspace;

/// <summary>
/// Composes the WinUI and Uno workspace window.
/// </summary>
public static class Composition
{
    // Registers the workspace and its root window on first use.
    static Composition()
    {
        // App.xaml declares the locator for its data templates; the designer may not load it.
        var locator = Application.Current?.Resources.TryGetValue("ViewLocator", out var resource) == true ? (ViewLocator)resource : new();
        Services = new ServiceCollection()
            .AddSingleton<IDialogService>(provider => new DialogService(new DialogManager(locator), provider.GetService))
            .AddTransient<MainViewModel>()
            .AddTransient<DocumentViewModel>()
            .AddTransient<PanelAViewModel>()
            .AddTransient<PanelBViewModel>()
            .BuildServiceProvider();
    }

    private static ServiceProvider Services { get; }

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
