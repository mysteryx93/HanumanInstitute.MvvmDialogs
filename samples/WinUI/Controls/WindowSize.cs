namespace MvvmDialogs.Samples;

/// <summary>
/// Sizes a window in scaled pixels, so that a size chosen to fit its content fits at any display scale.
/// </summary>
public static class WindowSize
{
    /// <summary>
    /// Resizes the window when it is first activated. Android, iOS and WebAssembly have no window size to set.
    /// </summary>
    /// <param name="window">The window to resize.</param>
    /// <param name="width">The width in scaled pixels.</param>
    /// <param name="height">The height in scaled pixels.</param>
    public static void ResizeOnActivation(this Window window, double width, double height)
    {
        if (OperatingSystem.IsAndroid() || OperatingSystem.IsIOS() || OperatingSystem.IsBrowser())
        {
            return;
        }
        window.Activated += Resize;

        // AppWindow.Resize takes physical pixels, and the display scale is known only once the window has content.
        void Resize(object sender, WindowActivatedEventArgs args)
        {
            if (args.WindowActivationState == WindowActivationState.Deactivated)
            {
                return;
            }
            window.Activated -= Resize;
            var scale = (window.Content as FrameworkElement)?.XamlRoot?.RasterizationScale ?? 1;
            window.AppWindow.Resize(new((int)Math.Round(width * scale), (int)Math.Round(height * scale)));
        }
    }
}
