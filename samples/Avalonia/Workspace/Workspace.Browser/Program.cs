[assembly: SupportedOSPlatform("browser")]

namespace AvaloniaWorkspace.Browser;

public static class Program
{
    // Mounts the single-page app once the WebAssembly runtime is ready.
    private static Task Main() =>
        AppBuilder.Configure<App>().UseReactiveUI(_ => { }).StartBrowserAppAsync("out");
}
