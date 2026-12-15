using ReactiveUI.Builder;
#if !WINDOWS
using Microsoft.UI.Dispatching;
using ReactiveUI.Primitives.Concurrency;
#endif

namespace MvvmDialogs.Samples.PhotoCraft;

public partial class App : Application
{
    public App() => InitializeComponent();

    // Opens a launcher whose canvases share one PhotoCraft process.
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
#if WINDOWS
        RxAppBuilder.CreateReactiveUIBuilder().WithWinUI().BuildApp();
#else
        // ReactiveUI 28 has no Uno package, so its UI work is scheduled on the Uno dispatcher queue.
        RxAppBuilder.CreateReactiveUIBuilder()
            .WithMainThreadScheduler(DispatcherQueue.GetForCurrentThread().ToSequencer())
            .WithCoreServices()
            .BuildApp();
#endif
        var dialogs = Composition.Get<IDialogService>();
        dialogs.Show(null, dialogs.CreateViewModel<PhotoCraftWorkspaceViewModel>());
    }
}
