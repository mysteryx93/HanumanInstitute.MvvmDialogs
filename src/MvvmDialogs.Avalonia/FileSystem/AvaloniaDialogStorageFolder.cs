namespace HanumanInstitute.MvvmDialogs.Avalonia;

/// <inheritdoc cref="IDialogStorageFolder"/>
public class AvaloniaDialogStorageFolder : AvaloniaDialogStorageItem, IDialogStorageFolder
{
    /// <summary>
    /// Returns the Avalonia object source that was passed to the constructor. 
    /// </summary>
    public IStorageFolder Source { get; }

    /// <summary>
    /// Initializes a new instance of DialogStorageFolder as a bridge to specified Avalonia IStorageFolder.
    /// </summary>
    /// <param name="item">An Avalonia IStorageFolder from which to get the values.</param>
    public AvaloniaDialogStorageFolder(IStorageFolder item)
        : base(item)
    {
        Source = item;
    }

    /// <inheritdoc />
    public IAsyncEnumerable<IDialogStorageItem> GetItemsAsync()
    {
        var list = Source.GetItemsAsync();
        return list.Select(x => x is IStorageFile f ? (IDialogStorageItem)new AvaloniaDialogStorageFile(f) : new AvaloniaDialogStorageFolder((IStorageFolder)x));
    }

    /// <inheritdoc />
    public async Task<IDialogStorageFile?> GetFileAsync(string name)
    {
        var result = await Source.GetFileAsync(name);
        return result?.ToDialog();
    }

    /// <inheritdoc />
    public async Task<IDialogStorageFolder?> GetFolderAsync(string name)
    {
        var result = await Source.GetFolderAsync(name);
        return result?.ToDialog();
    }

    /// <inheritdoc />
    public async Task<IDialogStorageFile?> CreateFileAsync(string name)
    {
        var result = await Source.CreateFileAsync(name);
        return result?.ToDialog();
    }

    /// <inheritdoc />
    public async Task<IDialogStorageFolder?> CreateFolderAsync(string name)
    {
        var result = await Source.CreateFolderAsync(name);
        return result?.ToDialog();
    }
}
