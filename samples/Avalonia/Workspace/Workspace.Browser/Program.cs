[assembly: SupportedOSPlatform("browser")]

namespace AvaloniaWorkspace.Browser;

/// <summary>
/// Hosts the dock workspace in the browser's Avalonia surface.
/// </summary>
public static class Program
{
    // Mounts the single-page app once the WebAssembly runtime is ready.
    private static Task Main() =>
        AppBuilder.Configure<App>().UseReactiveUI(_ => { }).StartBrowserAppAsync("out");
}
