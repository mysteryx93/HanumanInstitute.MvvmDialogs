namespace OokiiFolderPicker;

/// <summary>
/// Starts the Windows folder picker example.
/// </summary>
public static class Program
{
    [STAThread]
    private static void Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    /// <summary>
    /// Configures the desktop application and XAML previewer.
    /// </summary>
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect();
}
