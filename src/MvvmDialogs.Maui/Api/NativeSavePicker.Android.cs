#if ANDROID
using Android.Content;
using Android.Webkit;
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;

namespace HanumanInstitute.MvvmDialogs.Maui.Api;

internal static partial class NativeSavePicker
{
    /// <summary>
    /// Creates a writable document using Android's system picker.
    /// </summary>
    /// <param name="owner">The page in the activity presenting the picker.</param>
    /// <param name="settings">The save dialog settings.</param>
    /// <param name="name">The initial filename.</param>
    /// <param name="mimeType">The MIME type registered by the factory, if available.</param>
    /// <param name="token">Cancellation when the dialog owner closes.</param>
    /// <returns>The selected document, or null on dismissal.</returns>
    /// <exception cref="InvalidOperationException">The owner's activity cannot launch a document picker.</exception>
    /// <exception cref="OperationCanceledException">The dialog owner closes.</exception>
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
