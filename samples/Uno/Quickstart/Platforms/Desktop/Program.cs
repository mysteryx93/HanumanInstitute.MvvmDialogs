using Uno.UI.Hosting;

namespace MvvmDialogs.Samples.Quickstart;

/// <summary>
/// Starts the Quickstart demo on the Uno desktop host.
/// </summary>
public class Program
{
    [STAThread]
    public static void Main(string[] args)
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
