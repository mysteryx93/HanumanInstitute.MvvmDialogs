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
            var factory = new OokiiFolderDialogFactory(new DialogFactory());
            var dialogs = new DialogService(new DialogManager(new ViewLocatorBase(), factory));
            dialogs.Show(null, new MainViewModel(dialogs));
        }

        base.OnFrameworkInitializationCompleted();
    }
}
