using Avalonia.Controls.ApplicationLifetimes;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

public class HeadlessDesktopApplication : Application
{
    public static IClassicDesktopStyleApplicationLifetime Lifetime { get; private set; }

    // Starts a headless application with a desktop lifetime.
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<HeadlessDesktopApplication>().UseHeadless(new());

    public override void RegisterServices()
    {
        var lifetime = new Mock<IClassicDesktopStyleApplicationLifetime>();
        lifetime.SetupProperty(x => x.MainWindow);
        ApplicationLifetime = Lifetime = lifetime.Object;
        base.RegisterServices();
    }
}
