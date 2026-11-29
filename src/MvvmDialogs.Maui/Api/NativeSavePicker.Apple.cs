#if IOS || MACCATALYST
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;

namespace HanumanInstitute.MvvmDialogs.Maui.Api;

internal static partial class NativeSavePicker
{
    /// <summary>
    /// Asks for a filename and a writable folder in the owner's window.
    /// </summary>
    /// <param name="owner">The page presenting the save dialog.</param>
    /// <param name="settings">The save dialog settings.</param>
    /// <param name="name">The initial filename.</param>
    /// <param name="token">Cancellation when the dialog owner closes.</param>
    /// <returns>The writable destination, or null on dismissal.</returns>
    /// <exception cref="InvalidOperationException">The owner's native window is unavailable.</exception>
    /// <exception cref="OperationCanceledException">The dialog owner closes.</exception>
    internal static async Task<IDialogStorageFile?> ShowAsync(
        Page owner, SaveFileDialogSettings settings, string name, CancellationToken token)
    {
        var title = string.IsNullOrEmpty(settings.Title) ? "Save file" : settings.Title;
        var defaultExtension = System.IO.Path.GetExtension(name);
        var message = "Enter a filename.";
        while (true)
        {
            token.ThrowIfCancellationRequested();
            var entered = await owner.DisplayPromptAsync(title, message, "Choose folder", "Cancel", initialValue: name);
            token.ThrowIfCancellationRequested();
            if (entered == null)
            {
                return null;
            }

            if (IsFileName(entered))
            {
                name = WithExtension(entered, defaultExtension);
                break;
            }
            message = "Enter a filename without a directory.";
        }

        var folders = await AppleFolderPicker.PickAsync(owner, settings.SuggestedStartLocation?.Path, false, token);
        var folder = folders.FirstOrDefault();
        if (folder == null)
        {
            return null;
        }

        var file = new AppleDialogStorageFile(new AppleStorageLocation(folder).Child(name));
        var accepted = false;
        try
        {
            var exists = await file.ExistsAsync();
            token.ThrowIfCancellationRequested();
            if (exists)
            {
                if (settings.ShowOverwritePrompt != false &&
                    !await owner.DisplayAlertAsync(title, $"Replace “{name}”?", "Replace", "Cancel"))
                {
                    return null;
                }
                file.AllowReplacement();
            }

            token.ThrowIfCancellationRequested();
            accepted = true;
            return file;
        }
        finally
        {
            if (!accepted)
            {
                file.Dispose();
            }
        }
    }

}
#endif
