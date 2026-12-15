using Avalonia.Controls.ApplicationLifetimes;
using OokiiFolderPicker.ViewModels;

namespace OokiiFolderPicker;

public class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (!Design.IsDesignMode && ApplicationLifetime is IClassicDesktopStyleApplicationLifetime)
        {
            var dialogs = Composition.Get<IDialogService>();
            dialogs.Show(null, dialogs.CreateViewModel<MainViewModel>());
        }

        base.OnFrameworkInitializationCompleted();
    }
}
