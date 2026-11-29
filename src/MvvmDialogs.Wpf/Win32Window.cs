namespace HanumanInstitute.MvvmDialogs.Wpf;

// Class describing a IWin32Window wrapper around a WPF window.
internal class Win32Window : IWin32Window
{
    // Initializes a new instance of the Win32Window class.
    public Win32Window(Window window) => Handle = new WindowInteropHelper(window).Handle;

    public IntPtr Handle { get; }
}
