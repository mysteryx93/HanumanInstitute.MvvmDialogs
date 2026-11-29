#if ANDROID || IOS || MACCATALYST
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;
#if ANDROID
using Android.Content;
using Android.Provider;
#endif

namespace HanumanInstitute.MvvmDialogs.Maui.Api;

/// <summary>
/// Presents the platform's folder picker and wraps its storage results.
/// </summary>
internal static class NativeFolderPicker
{
    /// <summary>
    /// Lets the user select folders in the owner's window.
    /// </summary>
    /// <param name="owner">The page presenting the picker.</param>
    /// <param name="settings">The folder picker settings.</param>
    /// <param name="token">Cancellation when the dialog owner closes.</param>
    /// <returns>The selected folders, or an empty array on dismissal.</returns>
    /// <exception cref="OperationCanceledException">The dialog owner closes.</exception>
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
        return folders.Select(folder => (IDialogStorageFolder)new AppleDialogStorageFolder(new AppleStorageLocation(folder))).ToArray();
#endif
    }
}
#endif
