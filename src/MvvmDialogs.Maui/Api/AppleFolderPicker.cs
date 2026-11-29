#if IOS || MACCATALYST
using Foundation;
using UIKit;
using UniformTypeIdentifiers;

namespace HanumanInstitute.MvvmDialogs.Maui.Api;

/// <summary>
/// Presents UIKit's document picker in folder selection mode.
/// </summary>
internal static class AppleFolderPicker
{
    /// <summary>
    /// Gets security-scoped folders from UIKit in the owner's window.
    /// </summary>
    /// <param name="owner">The page presenting the folder picker.</param>
    /// <param name="startLocation">The initial folder, when the provider supplies a file URL.</param>
    /// <param name="allowMultiple">Whether multiple folders can be selected.</param>
    /// <param name="token">Cancellation when the dialog owner closes.</param>
    /// <returns>The selected folders, or an empty array on dismissal.</returns>
    /// <exception cref="InvalidOperationException">The owner's native window is unavailable.</exception>
    /// <exception cref="OperationCanceledException">The dialog owner closes.</exception>
    internal static async Task<NSUrl[]> PickAsync(Page owner, Uri? startLocation, bool allowMultiple, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var presenter = (owner.Window?.Handler?.PlatformView as UIWindow)?.RootViewController ??
            throw new InvalidOperationException("The folder picker requires an open MAUI window.");
        while (presenter.PresentedViewController is { IsBeingDismissed: false } presented)
        {
            presenter = presented;
        }

        using var initialUrl = startLocation is { IsAbsoluteUri: true, IsFile: true }
            ? NSUrl.FromString(startLocation.AbsoluteUri)
            : null;
        using var picker = new UIDocumentPickerViewController([UTTypes.Folder], asCopy: false)
        {
            DirectoryUrl = initialUrl,
            AllowsMultipleSelection = allowMultiple,
            ModalPresentationStyle = UIModalPresentationStyle.FullScreen
        };
        var completion = new TaskCompletionSource<NSUrl[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        picker.DidPickDocumentAtUrls += Picked;
        picker.WasCancelled += Cancelled;
        try
        {
            await presenter.PresentViewControllerAsync(picker, true);
            return await completion.Task.WaitAsync(token);
        }
        finally
        {
            picker.DidPickDocumentAtUrls -= Picked;
            picker.WasCancelled -= Cancelled;
            if (picker is { PresentingViewController: not null, IsBeingDismissed: false })
            {
                await picker.DismissViewControllerAsync(true);
            }
        }

        void Picked(object? sender, UIDocumentPickedAtUrlsEventArgs args) => completion.TrySetResult(args.Urls);
        void Cancelled(object? sender, EventArgs args) => completion.TrySetResult([]);
    }
}
#endif
