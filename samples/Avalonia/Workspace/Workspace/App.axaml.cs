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
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.Exit += (_, _) => Composition.Services.Dispose();
            }
            var dialogs = Composition.Get<IDialogService>();
            dialogs.Show(null, dialogs.CreateViewModel<MainViewModel>());
        }
        base.OnFrameworkInitializationCompleted();
    }
}
