using System.Threading;
using MvvmDialogs.Samples.PhotoCraft;
using ReactiveUI.Primitives.Concurrency;

namespace MauiPhotoCraft;

public class App : Application
{
        protected override Window CreateWindow(IActivationState? activationState)
    {
        if (SynchronizationContext.Current is { } context)
        {
            RxSchedulers.MainThreadScheduler = new SynchronizationContextSequencer(context);
        }

        var locator = new GeneratedViewLocator();
        var manager = new DialogManager(locator);
        var dialogs = new DialogService(manager);
        var workspace = new PhotoCraftWorkspaceViewModel(dialogs);
        return manager.CreateWindow(workspace);
    }
}
