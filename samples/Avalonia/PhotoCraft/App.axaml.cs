using Avalonia.Controls.ApplicationLifetimes;
using MvvmDialogs.Samples.PhotoCraft;

namespace AvaloniaPhotoCraft;

public class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime && !Design.IsDesignMode)
        {
            var dialogs = Composition.Get<IDialogService>();
            dialogs.Show(null, dialogs.CreateViewModel<PhotoCraftWorkspaceViewModel>());
        }

        base.OnFrameworkInitializationCompleted();
    }
}
