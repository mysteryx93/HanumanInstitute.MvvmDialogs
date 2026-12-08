using AvaloniaGallery.ViewModels;

namespace AvaloniaGallery;

public class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (!Design.IsDesignMode)
        {
            var dialogs = Composition.Configure().GetService<IDialogService>()!;
            dialogs.Show(null, dialogs.CreateViewModel<MainViewModel>());
        }

        base.OnFrameworkInitializationCompleted();
    }
}
