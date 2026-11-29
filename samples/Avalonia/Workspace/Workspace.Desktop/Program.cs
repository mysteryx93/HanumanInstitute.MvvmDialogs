namespace AvaloniaWorkspace.Desktop;

/// <summary>
/// Starts the dock workspace with an Avalonia desktop backend.
/// </summary>
public static class Program
{
    [STAThread]
    private static void Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    /// <summary>
    /// Configures the app for desktop and the XAML previewer.
    /// </summary>
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect().UseWaylandWithFallback().UseReactiveUI(_ => { });
}
