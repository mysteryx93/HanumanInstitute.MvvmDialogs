#if ANDROID
using Android.Content;
using Android.Database;
using Android.Provider;
using AndroidUri = Android.Net.Uri;

namespace HanumanInstitute.MvvmDialogs.Maui.Api;

// Opens a document using the access granted by Android's document picker.
internal class AndroidDialogStorageFile(
    ContentResolver resolver, AndroidUri uri, string suggestedName, IDialogStorageFolder? parent = null) : IDialogStorageFile
{
    public string Name => ReadColumn(IOpenableColumns.DisplayName, x => x.GetString(0)) ?? suggestedName;

    public Uri Path => new(uri.ToString()!);

    public string? LocalPath => null;

    public Task<Stream> OpenReadAsync() => Task.Run(() =>
        resolver.OpenInputStream(uri) ?? throw new IOException("The document provider could not open the file for reading."));

    public Task<Stream> OpenWriteAsync() => Task.Run(() =>
        resolver.OpenOutputStream(uri, "wt") ?? throw new IOException("The document provider could not open the file for writing."));

    public Task DeleteAsync() => Task.Run(() =>
    {
        if (!DocumentsContract.DeleteDocument(resolver, uri))
        {
            throw new IOException("The document provider could not delete the file.");
        }
    });

    public Task<IDialogStorageFolder?> GetParentAsync() => Task.FromResult(parent);

    public Task<IDialogStorageItem?> MoveAsync(IDialogStorageFolder destination) => Task.FromResult<IDialogStorageItem?>(null);

    public Task<DesktopDialogStorageItemProperties> GetBasicPropertiesAsync() => Task.Run(() =>
        new DesktopDialogStorageItemProperties(ReadColumn<ulong?>(IOpenableColumns.Size, x => (ulong)x.GetLong(0))));

    public void Dispose() => uri.Dispose();

    // Reads provider metadata without assuming a physical filesystem path.
    private T? ReadColumn<T>(string column, Func<ICursor, T> read)
    {
        using var cursor = resolver.Query(uri, [column], null, null, null);
        return cursor is not null && cursor.MoveToFirst() && cursor.GetColumnIndex(column) == 0 && !cursor.IsNull(0)
            ? read(cursor)
            : default;
    }
}
#endif
