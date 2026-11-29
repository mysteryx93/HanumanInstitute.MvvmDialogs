using AvaloniaGallery.ViewModels;

namespace AvaloniaGallery;

/// <summary>
/// Composes the gallery and opens its root view through the dialog service.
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
            var dialogs = Composition.Configure().GetService<IDialogService>()!;
            dialogs.Show(null, dialogs.CreateViewModel<MainViewModel>());
        }

        base.OnFrameworkInitializationCompleted();
    }
}
