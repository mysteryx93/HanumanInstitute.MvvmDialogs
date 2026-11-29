using ReactiveUI.Avalonia;

namespace AvaloniaPhotoCraft;

// Starts the PhotoCraft launcher on Avalonia desktop.
internal static class Program
{
    [STAThread]
    private static void Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    // Configures PhotoCraft for desktop and the XAML previewer.
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect().UseReactiveUI(_ => { });
}
