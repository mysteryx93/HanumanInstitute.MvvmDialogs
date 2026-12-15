#if ANDROID || IOS || MACCATALYST
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;
#if ANDROID
using Android.Content;
using Android.Provider;
#endif

namespace HanumanInstitute.MvvmDialogs.Maui.Api;

// Presents the platform's folder picker and wraps its storage results.
internal static class NativeFolderPicker
{
    // Lets the user select folders in the owner's window.
    // The page presenting the picker.
    // The folder picker settings.
    // Cancellation when the dialog owner closes.
    // The selected folders, or an empty array on dismissal.
    // The dialog owner closes.
    internal static async Task<IDialogStorageFolder[]> ShowAsync(Page owner, OpenFolderDialogSettings settings, CancellationToken token)
    {
#if ANDROID
        using var intent = new Intent(Intent.ActionOpenDocumentTree);
        intent.AddFlags(ActivityFlags.GrantReadUriPermission | ActivityFlags.GrantWriteUriPermission);
        var (resolver, selected) = await AndroidDocumentPicker.PickAsync(owner, intent, settings.SuggestedStartLocation?.Path, token);
        using var tree = selected;
        if (tree == null)
        {
            return [];
        }
        var documentId = DocumentsContract.GetTreeDocumentId(tree) ??
            throw new IOException("The selected folder has no document ID.");
        return [new AndroidDialogStorageFolder(resolver, tree.ToString()!, documentId)];
#else
        var folders = await AppleFolderPicker.PickAsync(owner, settings.SuggestedStartLocation?.Path, settings.AllowMultiple == true, token);
        return folders.Select(x => (IDialogStorageFolder)new AppleDialogStorageFolder(new AppleStorageLocation(x))).ToArray();
#endif
    }
}
#endif
