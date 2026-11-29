using System.Threading;
using ReactiveUI.Primitives.Concurrency;

namespace MvvmDialogs.Samples.PhotoCraft;

// Registers the launcher window and the external PhotoCraft view on WinUI and Uno.
internal static class PhotoCraftApplication
{
    // Opens a launcher whose canvases share one PhotoCraft process.
    // The generated mappings for the launcher and external editor.
    internal static void Open(IViewLocator locator)
    {
        if (SynchronizationContext.Current is { } context)
        {
            RxSchedulers.MainThreadScheduler = new SynchronizationContextSequencer(context);
        }

        var dialogs = new DialogService(new DialogManager(locator));
        var workspace = new PhotoCraftWorkspaceViewModel(dialogs);
        dialogs.Show(null, workspace);
    }
}
