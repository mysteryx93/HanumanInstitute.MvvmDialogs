namespace AvaloniaWorkspace.iOS;

/// <summary>
/// Starts UIKit with the dock workspace application delegate.
/// </summary>
public static class Program
{
    // Uses the same App and workspace views as the other Avalonia launchers.
    private static void Main(string[] args) => UIApplication.Main(args, null, typeof(AppDelegate));
}
