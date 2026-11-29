#if ANDROID
using Android.Content;
using Android.Provider;
using Android.Webkit;
using AndroidUri = Android.Net.Uri;

namespace HanumanInstitute.MvvmDialogs.Maui.Api;

/// <summary>
/// Navigates a directory within a document tree granted by Android's folder picker.
/// </summary>
internal class AndroidDialogStorageFolder(
    ContentResolver resolver, string treeUri, string documentId, string? displayName = null,
    AndroidDialogStorageFolder? parent = null) : IDialogStorageFolder
{
    /// <inheritdoc />
    public string Name => displayName ?? ReadName();

    /// <inheritdoc />
    public Uri Path
    {
        get
        {
            using var document = GetDocumentUri(documentId);
            return new(document.ToString()!);
        }
    }

    /// <inheritdoc />
    public string? LocalPath => null;

    /// <inheritdoc />
    public async IAsyncEnumerable<IDialogStorageItem> GetItemsAsync()
    {
        var children = await Task.Run(ReadChildren);
        foreach (var child in children)
        {
            yield return child.IsFolder ? WrapFolder(child) : WrapFile(child.Id, child.Name);
        }
    }

    /// <inheritdoc />
    public Task<IDialogStorageFile?> GetFileAsync(string name) => Task.Run(() =>
    {
        var entry = FindChild(name, isFolder: false);
        return entry == null ? null : WrapFile(entry.Id, entry.Name);
    });

    /// <inheritdoc />
    public Task<IDialogStorageFolder?> GetFolderAsync(string name) => Task.Run(() =>
    {
        var entry = FindChild(name, isFolder: true);
        return entry == null ? null : WrapFolder(entry);
    });

    /// <inheritdoc />
    public Task<IDialogStorageFile?> CreateFileAsync(string name) => Task.Run(() =>
    {
        var extension = System.IO.Path.GetExtension(name).TrimStart('.').ToLowerInvariant();
        var mimeType = MimeTypeMap.Singleton?.GetMimeTypeFromExtension(extension) ?? "application/octet-stream";
        return CreateDocument(name, mimeType) is { } childId ? WrapFile(childId, name) : null;
    });

    /// <inheritdoc />
    public Task<IDialogStorageFolder?> CreateFolderAsync(string name) => Task.Run<IDialogStorageFolder?>(() =>
        CreateDocument(name, DocumentsContract.Document.MimeTypeDir) is { } childId
            ? new AndroidDialogStorageFolder(resolver, treeUri, childId, parent: this)
            : null);

    /// <inheritdoc />
    public Task<IDialogStorageFolder?> GetParentAsync() => Task.FromResult<IDialogStorageFolder?>(parent);

    /// <inheritdoc />
    public Task DeleteAsync() => Task.Run(() =>
    {
        using var uri = GetDocumentUri(documentId);
        if (!DocumentsContract.DeleteDocument(resolver, uri))
        {
            throw new IOException("The document provider could not delete the folder.");
        }
    });

    /// <inheritdoc />
    public Task<IDialogStorageItem?> MoveAsync(IDialogStorageFolder destination) => Task.FromResult<IDialogStorageItem?>(null);

    /// <inheritdoc />
    public Task<DesktopDialogStorageItemProperties> GetBasicPropertiesAsync() => Task.Run(() =>
    {
        using var uri = GetDocumentUri(documentId);
        using var cursor = resolver.Query(uri, [DocumentsContract.Document.ColumnLastModified], null, null, null);
        var modified = cursor is not null && cursor.MoveToFirst() && !cursor.IsNull(0) && cursor.GetLong(0) > 0
            ? DateTimeOffset.FromUnixTimeMilliseconds(cursor.GetLong(0))
            : (DateTimeOffset?)null;
        return new DesktopDialogStorageItemProperties(dateModified: modified);
    });

    /// <inheritdoc />
    public void Dispose() { }

    // Obtains the name of a folder directly from its provider when it was picked or created.
    private string ReadName()
    {
        using var uri = GetDocumentUri(documentId);
        using var cursor = resolver.Query(uri, [DocumentsContract.Document.ColumnDisplayName], null, null, null);
        return cursor is not null && cursor.MoveToFirst() ? cursor.GetString(0) ?? documentId : documentId;
    }

    // Snapshots the selected provider's children before exposing managed results.
    private List<DocumentEntry> ReadChildren()
    {
        using var tree = AndroidUri.Parse(treeUri)!;
        using var children = DocumentsContract.BuildChildDocumentsUriUsingTree(tree, documentId) ??
            throw new IOException("The document provider could not locate the folder's children.");
        using var cursor = resolver.Query(children,
            [DocumentsContract.Document.ColumnDocumentId, DocumentsContract.Document.ColumnDisplayName, DocumentsContract.Document.ColumnMimeType],
            null, null, null) ?? throw new IOException("The document provider could not list the folder.");
        var entries = new List<DocumentEntry>();
        var idColumn = cursor.GetColumnIndexOrThrow(DocumentsContract.Document.ColumnDocumentId);
        var nameColumn = cursor.GetColumnIndexOrThrow(DocumentsContract.Document.ColumnDisplayName);
        var mimeColumn = cursor.GetColumnIndexOrThrow(DocumentsContract.Document.ColumnMimeType);
        while (cursor.MoveToNext())
        {
            if (cursor.GetString(idColumn) is { } id && cursor.GetString(nameColumn) is { } name)
            {
                entries.Add(new(id, name, cursor.GetString(mimeColumn) == DocumentsContract.Document.MimeTypeDir));
            }
        }
        return entries;
    }

    // Finds an immediate child by provider display name and kind.
    private DocumentEntry? FindChild(string name, bool isFolder) =>
        ReadChildren().FirstOrDefault(child => child.IsFolder == isFolder && child.Name == name);

    // Creates an item inside this directory through its document provider.
    private string? CreateDocument(string name, string mimeType)
    {
        using var directory = GetDocumentUri(documentId);
        using var created = DocumentsContract.CreateDocument(resolver, directory, mimeType, name);
        return created == null ? null : DocumentsContract.GetDocumentId(created);
    }

    // Preserves the tree grant for a descendant folder.
    private IDialogStorageFolder WrapFolder(DocumentEntry entry) =>
        new AndroidDialogStorageFolder(resolver, treeUri, entry.Id, entry.Name, this);

    // Builds a document URI within the selected tree for an independently usable child.
    private IDialogStorageFile WrapFile(string id, string name) =>
        new AndroidDialogStorageFile(resolver, GetDocumentUri(id), name, this);

    // Locates a document under the original Android tree grant.
    private AndroidUri GetDocumentUri(string id)
    {
        using var tree = AndroidUri.Parse(treeUri)!;
        return DocumentsContract.BuildDocumentUriUsingTree(tree, id) ??
            throw new IOException("The document provider could not locate the document.");
    }

    // Stores the provider metadata needed to wrap a child.
    private record DocumentEntry(string Id, string Name, bool IsFolder);
}
#endif
