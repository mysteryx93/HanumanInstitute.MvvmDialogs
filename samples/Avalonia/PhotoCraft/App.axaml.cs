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
            var locator = new GeneratedViewLocator();
            var factory = new DialogFactory().AddMessageBox();
            var dialogs = new DialogService(new DialogManager(locator, factory));
            dialogs.Show(null, new PhotoCraftWorkspaceViewModel(dialogs));
        }

        base.OnFrameworkInitializationCompleted();
    }
}
