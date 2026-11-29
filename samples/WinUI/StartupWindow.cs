using Windows.Graphics;

namespace MvvmDialogs.Samples;

/// <summary>
/// Applies the desktop window dimensions declared in the sample's XAML.
/// </summary>
public class StartupWindow : Window
{
    public StartupWindow() => Activated += ResizeWindow;

    public double StartupWidth { get; set; }
    public double StartupHeight { get; set; }

    // Waits for the platform to create the native window and provide its display scale.
    private void ResizeWindow(object sender, WindowActivatedEventArgs args)
    {
        if (args.WindowActivationState == WindowActivationState.Deactivated)
        {
            return;
        }
        Activated -= ResizeWindow;
        if (OperatingSystem.IsAndroid() || OperatingSystem.IsIOS() || OperatingSystem.IsBrowser())
        {
            return;
        }

        var scale = (Content as FrameworkElement)?.XamlRoot?.RasterizationScale ?? 1;
        var size = new SizeInt32(
            (int)Math.Round(StartupWidth * scale),
            (int)Math.Round(StartupHeight * scale));
        AppWindow.Resize(size);
    }
}
