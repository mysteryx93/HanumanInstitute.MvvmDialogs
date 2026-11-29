namespace MauiWorkspace;

/// <summary>
/// Sets the startup size of the Windows workspace.
/// </summary>
public class App : Application
{
        protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = base.CreateWindow(activationState);
        if (OperatingSystem.IsWindows())
        {
            window.Width = 1100;
            window.Height = 700;
        }
        return window;
    }
}
