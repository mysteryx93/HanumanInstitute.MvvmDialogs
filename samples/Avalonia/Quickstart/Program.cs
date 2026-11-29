namespace AvaloniaQuickstart;

/// <summary>
/// Starts the Avalonia desktop application.
/// </summary>
public static class Program
{
    [STAThread]
    private static void Main(string[] args) =>
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    /// <summary>
    /// Configures the desktop app for runtime and the XAML previewer.
    /// </summary>
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect();
}
