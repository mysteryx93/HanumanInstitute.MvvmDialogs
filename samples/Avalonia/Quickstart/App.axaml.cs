using Avalonia.Controls.ApplicationLifetimes;
using AvaloniaQuickstart.ViewModels;

namespace AvaloniaQuickstart;

public class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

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
