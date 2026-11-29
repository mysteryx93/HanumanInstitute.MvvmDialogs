using Avalonia.Controls.ApplicationLifetimes;
using OokiiFolderPicker.ViewModels;

namespace OokiiFolderPicker;

/// <summary>
/// Configures the custom folder picker and opens the main window.
/// </summary>
public class App : Application
{
    /// <inheritdoc />
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <inheritdoc />
    public override void OnFrameworkInitializationCompleted()
    {
        if (!Design.IsDesignMode && ApplicationLifetime is IClassicDesktopStyleApplicationLifetime)
        {
            var factory = new OokiiFolderDialogFactory(new DialogFactory());
            var dialogs = new DialogService(new DialogManager(new ViewLocatorBase(), factory));
            dialogs.Show(null, new MainViewModel(dialogs));
        }

        base.OnFrameworkInitializationCompleted();
    }
}
