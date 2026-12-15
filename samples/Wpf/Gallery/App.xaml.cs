using ReactiveUI.Builder;
using WpfGallery.ViewModels;

namespace WpfGallery;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        RxAppBuilder.CreateReactiveUIBuilder().WithWpf().BuildApp();
        var dialogs = Composition.Get<IDialogService>();
        dialogs.Show(null, dialogs.CreateViewModel<MainViewModel>());
    }
}
