using Uno.UI.Hosting;

namespace MvvmDialogs.Samples.PhotoCraft;

/// <summary>
/// Starts the PhotoCraft demo on the Uno desktop host.
/// </summary>
public static class Program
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
