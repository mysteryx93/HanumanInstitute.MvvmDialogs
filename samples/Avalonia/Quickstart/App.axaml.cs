using Avalonia.Controls.ApplicationLifetimes;
using AvaloniaQuickstart.ViewModels;

namespace AvaloniaQuickstart;

/// <summary>
/// Composes the quickstart's main window and dialog service.
/// </summary>
public class App : Application
{
    /// <inheritdoc />
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <inheritdoc />
    public override void OnFrameworkInitializationCompleted()
    {
        if (!Design.IsDesignMode && ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var services = Composition.Configure();
            desktop.Exit += (_, _) => services.Dispose();
            var dialogs = services.GetRequiredService<IDialogService>();
            dialogs.Show(null, dialogs.CreateViewModel<MainViewModel>());
        }

        base.OnFrameworkInitializationCompleted();
    }
}
