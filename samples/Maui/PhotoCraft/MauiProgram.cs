using Microsoft.Maui.Controls.Hosting;

namespace MauiPhotoCraft;

/// <summary>
/// Builds the MAUI launcher host.
/// </summary>
public static class MauiProgram
{
    /// <summary>
    /// Configures the application that creates the PhotoCraft launcher.
    /// </summary>
    /// <returns>The configured MAUI application.</returns>
    public static MauiApp CreateMauiApp() => MauiApp.CreateBuilder().UseMauiApp<App>().Build();
}
