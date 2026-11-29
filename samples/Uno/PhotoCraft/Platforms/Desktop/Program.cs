using Uno.UI.Hosting;

namespace UnoPhotoCraft;

// Starts the Uno desktop host on the current operating system.
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        var host = UnoPlatformHostBuilder.Create()
            .App(() => new App())
            .UseX11()
            .UseLinuxFrameBuffer()
            .UseMacOS()
            .UseWin32()
            .Build();
        host.Run();
    }
}
