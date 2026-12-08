using Avalonia.Controls.ApplicationLifetimes;
using MvvmDialogs.Samples.Workspace.ViewModels;

namespace AvaloniaWorkspace;

public class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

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
