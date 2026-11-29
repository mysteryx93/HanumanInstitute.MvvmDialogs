namespace AvaloniaGallery.iOS;

/// <summary>
/// Starts UIKit with the gallery application delegate.
/// </summary>
public static class Program
{
    // Uses the same App and gallery views as the other Avalonia launchers.
    private static void Main(string[] args) => UIApplication.Main(args, null, typeof(AppDelegate));
}
