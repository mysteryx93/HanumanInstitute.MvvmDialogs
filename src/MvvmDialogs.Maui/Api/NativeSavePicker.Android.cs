#if ANDROID
using Android.Content;
using Android.Webkit;
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;

namespace HanumanInstitute.MvvmDialogs.Maui.Api;

internal static partial class NativeSavePicker
{
    // Creates a writable document using Android's system picker.
    // The page in the activity presenting the picker.
    // The save dialog settings.
    // The initial filename.
    // The MIME type registered by the factory, if available.
    // Cancellation when the dialog owner closes.
    // The selected document, or null on dismissal.
    // The owner's activity cannot launch a document picker.
    // The dialog owner closes.
    internal static async Task<IDialogStorageFile?> ShowAsync(
        Page owner, SaveFileDialogSettings settings, string name, string? mimeType, CancellationToken token)
    {
        using var intent = new Intent(Intent.ActionCreateDocument);
        intent.AddCategory(Intent.CategoryOpenable);
        var extension = System.IO.Path.GetExtension(name).TrimStart('.').ToLowerInvariant();
        intent.SetType(mimeType ?? MimeTypeMap.Singleton?.GetMimeTypeFromExtension(extension) ?? "application/octet-stream");
        intent.PutExtra(Intent.ExtraTitle, name);
        var (resolver, uri) = await AndroidDocumentPicker.PickAsync(owner, intent, settings.SuggestedStartLocation?.Path, token);
        return uri == null ? null : new AndroidDialogStorageFile(resolver, uri, name);
    }
}
#endif
