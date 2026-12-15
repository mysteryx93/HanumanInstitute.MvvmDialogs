#if IOS || MACCATALYST
using Foundation;

namespace HanumanInstitute.MvvmDialogs.Maui.Api;

// Enumerates and changes a directory selected through the Apple document picker.
internal class AppleDialogStorageFolder(AppleStorageLocation location) : IDialogStorageFolder
{
    public string Name => location.Name;

    public Uri Path => location.Path;

    public string? LocalPath => null;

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

    public Task<IDialogStorageFile?> GetFileAsync(string name) => Task.Run<IDialogStorageFile?>(() =>
    {
        var child = location.Child(name);
        return child.Access(File.Exists) ? new AppleDialogStorageFile(child, canReplace: true) : null;
    });

    public Task<IDialogStorageFolder?> GetFolderAsync(string name) => Task.Run<IDialogStorageFolder?>(() =>
    {
        var child = location.Child(name);
        return child.Access(Directory.Exists) ? new AppleDialogStorageFolder(child) : null;
    });

    public Task<IDialogStorageFile?> CreateFileAsync(string name) => Task.Run<IDialogStorageFile?>(() =>
    {
        var child = location.Child(name);
        return child.Write(0, path =>
        {
            using var stream = File.Open(path, FileMode.OpenOrCreate, FileAccess.Write);
            return new AppleDialogStorageFile(child, canReplace: true);
        });
    });

    public Task<IDialogStorageFolder?> CreateFolderAsync(string name) => Task.Run<IDialogStorageFolder?>(() =>
    {
        var child = location.Child(name);
        return child.Write(0, path =>
        {
            Directory.CreateDirectory(path);
            return new AppleDialogStorageFolder(child);
        });
    });

    public Task<IDialogStorageFolder?> GetParentAsync() =>
        Task.FromResult<IDialogStorageFolder?>(location.Parent is { } parent ? new AppleDialogStorageFolder(parent) : null);

    public Task DeleteAsync() => Task.Run(() => location.Write(NSFileCoordinatorWritingOptions.ForDeleting, path =>
    {
        Directory.Delete(path, recursive: true);
        return true;
    }));

    public Task<IDialogStorageItem?> MoveAsync(IDialogStorageFolder destination) => Task.FromResult<IDialogStorageItem?>(null);

    public Task<DesktopDialogStorageItemProperties> GetBasicPropertiesAsync() => Task.Run(() => location.Read(path =>
    {
        var info = new DirectoryInfo(path);
        return info.Exists ? new(null, info.CreationTimeUtc, info.LastWriteTimeUtc) : new DesktopDialogStorageItemProperties();
    }));

    public void Dispose() { }

    // Retains the selected security scope for each returned child.
    private IDialogStorageItem CreateItem(FileSystemInfo item) => item is DirectoryInfo
        ? new AppleDialogStorageFolder(location.Child(item.Name))
        : new AppleDialogStorageFile(location.Child(item.Name), canReplace: true);
}
#endif
