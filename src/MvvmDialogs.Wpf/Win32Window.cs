namespace HanumanInstitute.MvvmDialogs.Wpf;

/// <summary>
/// Adapts a WPF window to the owner interface used by Windows Forms dialogs.
/// </summary>
public class Win32Window : IWin32Window
{
    /// <summary>
    /// Captures the window's current native handle.
    /// </summary>
    /// <param name="window">The WPF window to use as the owner.</param>
    /// <exception cref="ArgumentNullException">The window is null.</exception>
    public Win32Window(Window window) => Handle = new WindowInteropHelper(window).Handle;

    /// <summary>
    /// Gets the captured handle. It is zero if the window had no native handle when wrapped.
    /// </summary>
    public IntPtr Handle { get; }
}
