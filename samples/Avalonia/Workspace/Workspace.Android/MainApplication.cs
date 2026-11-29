namespace AvaloniaWorkspace.Android;

/// <summary>
/// Starts Avalonia and ReactiveUI for the Android process.
/// </summary>
[ApplicationAttribute]
public class MainApplication : AvaloniaAndroidApplication<App>
{
    // Wraps the application instance supplied by Android.
    protected MainApplication(IntPtr handle, JniHandleOwnership ownership)
        : base(handle, ownership)
    {
    }

        protected override AppBuilder CustomizeAppBuilder(AppBuilder builder) =>
        base.CustomizeAppBuilder(builder).UseReactiveUI(_ => { });
}
