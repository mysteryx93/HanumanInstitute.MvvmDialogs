using MvvmDialogs.Samples.Workspace.ViewModels;
using ReactiveUI.Builder;

namespace WpfWorkspace;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        RxAppBuilder.CreateReactiveUIBuilder().WithWpf().BuildApp();
        Exit += (_, _) => Composition.Services.Dispose();
        var dialogs = Composition.Get<IDialogService>();
        dialogs.Show(null, dialogs.CreateViewModel<MainViewModel>());
    }
}
