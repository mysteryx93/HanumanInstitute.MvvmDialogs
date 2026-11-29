namespace AvaloniaWorkspace.iOS;

/// <summary>
/// Starts the dock workspace in the iOS application lifetime.
/// </summary>
[Register("AppDelegate")]
public class AppDelegate : AvaloniaAppDelegate<App>
{
        protected override AppBuilder CustomizeAppBuilder(AppBuilder builder) => builder.UseReactiveUI(_ => { });
}
