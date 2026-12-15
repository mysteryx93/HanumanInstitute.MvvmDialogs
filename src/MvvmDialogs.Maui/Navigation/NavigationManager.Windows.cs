#if WINDOWS
using Microsoft.UI.Windowing;
using NativeWindow = Microsoft.UI.Xaml.Window;

namespace HanumanInstitute.MvvmDialogs.Maui.Navigation;

public partial class NavigationManager
{
    private AppWindow? _appWindow;

    // Subscribe after MAUI creates the native window.
    partial void AttachNativeClose()
    {
        DetachNativeClose();
        if (Window?.Handler?.PlatformView is NativeWindow nativeWindow)
        {
            _appWindow = nativeWindow.AppWindow;
            _appWindow.Closing += NativeWindowClosing;
        }
    }

    // Release the subscription when MAUI destroys the window.
    partial void DetachNativeClose()
    {
        if (_appWindow is { } appWindow)
        {
            appWindow.Closing -= NativeWindowClosing;
            _appWindow = null;
        }
    }

    // Keep the window open while the ViewModel decides.
    private void NativeWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (!args.Cancel)
        {
            args.Cancel = OnWindowClosing();
        }
    }
}
#endif
