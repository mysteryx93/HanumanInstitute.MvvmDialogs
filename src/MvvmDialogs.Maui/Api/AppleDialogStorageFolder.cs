#if IOS || MACCATALYST
using Foundation;

namespace HanumanInstitute.MvvmDialogs.Maui.Api;

/// <summary>
/// Enumerates and changes a directory selected through the Apple document picker.
/// </summary>
internal class AppleDialogStorageFolder(AppleStorageLocation location) : IDialogStorageFolder
{
    /// <inheritdoc />
    public string Name => location.Name;

    /// <inheritdoc />
    public Uri Path => location.Path;

    /// <inheritdoc />
    public string? LocalPath => null;

    /// <inheritdoc />
    public async IAsyncEnumerable<IDialogStorageItem> GetItemsAsync()
    {
        var items = await Task.Run(() => location.Read(path => new DirectoryInfo(path)
            .EnumerateFileSystemInfos()
            .Select(CreateItem)
            .ToArray()));
        foreach (var item in items)
        {
            yield return item;
        }
    }

    /// <inheritdoc />
    public Task<IDialogStorageFile?> GetFileAsync(string name) => Task.Run<IDialogStorageFile?>(() =>
    {
        var child = location.Child(name);
        return child.Access(File.Exists) ? new AppleDialogStorageFile(child, canReplace: true) : null;
    });

    /// <inheritdoc />
    public Task<IDialogStorageFolder?> GetFolderAsync(string name) => Task.Run<IDialogStorageFolder?>(() =>
    {
        var child = location.Child(name);
        return child.Access(Directory.Exists) ? new AppleDialogStorageFolder(child) : null;
    });

    /// <inheritdoc />
    public Task<IDialogStorageFile?> CreateFileAsync(string name) => Task.Run<IDialogStorageFile?>(() =>
    {
        var child = location.Child(name);
        return child.Write(0, path =>
        {
            using var stream = File.Open(path, FileMode.OpenOrCreate, FileAccess.Write);
            return new AppleDialogStorageFile(child, canReplace: true);
        });
    });

    /// <inheritdoc />
    public Task<IDialogStorageFolder?> CreateFolderAsync(string name) => Task.Run<IDialogStorageFolder?>(() =>
    {
        var child = location.Child(name);
        return child.Write(0, path =>
        {
            Directory.CreateDirectory(path);
            return new AppleDialogStorageFolder(child);
        });
    });

    /// <inheritdoc />
    public Task<IDialogStorageFolder?> GetParentAsync() =>
        Task.FromResult<IDialogStorageFolder?>(location.Parent is { } parent ? new AppleDialogStorageFolder(parent) : null);

    /// <inheritdoc />
    public Task DeleteAsync() => Task.Run(() => location.Write(NSFileCoordinatorWritingOptions.ForDeleting, path =>
    {
        Directory.Delete(path, recursive: true);
        return true;
    }));

    /// <inheritdoc />
    public Task<IDialogStorageItem?> MoveAsync(IDialogStorageFolder destination) => Task.FromResult<IDialogStorageItem?>(null);

    /// <inheritdoc />
    public Task<DesktopDialogStorageItemProperties> GetBasicPropertiesAsync() => Task.Run(() => location.Read(path =>
    {
        var info = new DirectoryInfo(path);
        return info.Exists ? new(null, info.CreationTimeUtc, info.LastWriteTimeUtc) : new DesktopDialogStorageItemProperties();
    }));

    /// <inheritdoc />
    public void Dispose() { }

    // Retains the selected security scope for each returned child.
    private IDialogStorageItem CreateItem(FileSystemInfo item) => item is DirectoryInfo
        ? new AppleDialogStorageFolder(location.Child(item.Name))
        : new AppleDialogStorageFile(location.Child(item.Name), canReplace: true);
}
#endif
