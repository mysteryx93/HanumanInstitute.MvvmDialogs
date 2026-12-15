using Windows.Storage;

namespace HanumanInstitute.MvvmDialogs.WinUI;

/// <inheritdoc />
public class UnoDialogStorageFolder(StorageFolder folder) : UnoDialogStorageItem(folder), IDialogStorageFolder
{
    /// <summary>
    /// Gets the native Uno folder backing the selection.
    /// </summary>
    public StorageFolder Source => folder;

    /// <inheritdoc />
    public async IAsyncEnumerable<IDialogStorageItem> GetItemsAsync()
    {
        foreach (var item in await folder.GetItemsAsync())
        {
            if (item is StorageFile file)
            {
                yield return new UnoDialogStorageFile(file);
            }
            else if (item is StorageFolder subfolder)
            {
                yield return new UnoDialogStorageFolder(subfolder);
            }
        }
    }

    /// <inheritdoc />
    public async Task<IDialogStorageFile?> GetFileAsync(string name) =>
        await folder.TryGetItemAsync(name) is StorageFile file ? new UnoDialogStorageFile(file) : null;

    /// <inheritdoc />
    public async Task<IDialogStorageFolder?> GetFolderAsync(string name) =>
        await folder.TryGetItemAsync(name) is StorageFolder subfolder ? new UnoDialogStorageFolder(subfolder) : null;

    /// <inheritdoc />
    public async Task<IDialogStorageFile?> CreateFileAsync(string name) => new UnoDialogStorageFile(await folder.CreateFileAsync(name));
    /// <inheritdoc />
    public async Task<IDialogStorageFolder?> CreateFolderAsync(string name) => new UnoDialogStorageFolder(await folder.CreateFolderAsync(name));
    /// <inheritdoc />
    public override Task<IDialogStorageItem?> MoveAsync(IDialogStorageFolder destination) => Task.FromResult<IDialogStorageItem?>(null);
}
