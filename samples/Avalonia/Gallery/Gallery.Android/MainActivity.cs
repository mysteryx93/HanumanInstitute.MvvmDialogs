namespace AvaloniaGallery.Android;

/// <summary>
/// Hosts the single-page gallery and forwards Android Back through Avalonia.
/// </summary>
[Activity(
    Label = "MvvmDialogs Gallery",
    Theme = "@style/GalleryTheme",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity;
