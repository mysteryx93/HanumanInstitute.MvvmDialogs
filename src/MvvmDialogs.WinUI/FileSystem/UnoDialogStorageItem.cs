using Windows.Storage;

namespace HanumanInstitute.MvvmDialogs.WinUI;

/// <inheritdoc />
public abstract class UnoDialogStorageItem(IStorageItem item) : IDialogStorageItem
{
    /// <inheritdoc />
    public string Name => item.Name;
    /// <inheritdoc />
    public Uri Path => item.Path is { Length: > 0 } path ? new(path, UriKind.RelativeOrAbsolute) : new(Name, UriKind.Relative);
    /// <inheritdoc />
    public string? LocalPath
    {
        get
        {
            if (OperatingSystem.IsBrowser())
            {
                return null;
            }

            var path = Path;
            return path.IsAbsoluteUri && path.IsFile ? path.LocalPath : null;
        }
    }

    /// <inheritdoc />
    public async Task<DesktopDialogStorageItemProperties> GetBasicPropertiesAsync()
    {
        var properties = await item.GetBasicPropertiesAsync();
        return new(item is StorageFile ? properties.Size : null, item.DateCreated, properties.DateModified);
    }

    /// <inheritdoc />
    public async Task<IDialogStorageFolder?> GetParentAsync() =>
        item is IStorageItem2 storage && await storage.GetParentAsync() is { } parent ? new UnoDialogStorageFolder(parent) : null;

    /// <inheritdoc />
    public async Task DeleteAsync() => await item.DeleteAsync();
    /// <inheritdoc />
    public abstract Task<IDialogStorageItem?> MoveAsync(IDialogStorageFolder destination);
    /// <inheritdoc />
    public void Dispose() { }
}
