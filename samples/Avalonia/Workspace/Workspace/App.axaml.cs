using Avalonia.Controls.ApplicationLifetimes;
using MvvmDialogs.Samples.Workspace.ViewModels;

namespace AvaloniaWorkspace;

/// <summary>
/// Opens the same workspace in desktop and single-view hosts.
/// </summary>
public class App : Application
{
    /// <inheritdoc />
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <inheritdoc />
    public override void OnFrameworkInitializationCompleted()
    {
        if (!Design.IsDesignMode)
        {
            var services = Composition.Configure();
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.Exit += (_, _) => services.Dispose();
            }
            var dialogs = services.GetRequiredService<IDialogService>();
            dialogs.Show(null, dialogs.CreateViewModel<MainViewModel>());
        }
        base.OnFrameworkInitializationCompleted();
    }
}
