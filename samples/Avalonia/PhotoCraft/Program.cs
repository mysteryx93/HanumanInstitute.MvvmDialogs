using ReactiveUI.Avalonia;

namespace AvaloniaPhotoCraft;

/// <summary>
/// Starts the PhotoCraft launcher on Avalonia desktop.
/// </summary>
public static class Program
{
    [STAThread]
    private static void Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    /// <summary>
    /// Configures PhotoCraft for desktop and the XAML previewer.
    /// </summary>
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect().UseReactiveUI(_ => { });
}
