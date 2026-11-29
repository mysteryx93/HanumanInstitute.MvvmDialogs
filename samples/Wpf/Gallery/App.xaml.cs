using ReactiveUI.Builder;
using WpfGallery.ViewModels;

namespace WpfGallery;

/// <summary>
/// Composes and opens the WPF Gallery.
/// </summary>
public partial class App : Application
{
        protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        RxAppBuilder.CreateReactiveUIBuilder().WithWpf().BuildApp();
        var dialogs = Composition.Configure().GetService<IDialogService>()!;
        dialogs.Show(null, dialogs.CreateViewModel<MainViewModel>());
    }
}
