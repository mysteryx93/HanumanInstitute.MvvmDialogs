namespace HanumanInstitute.MvvmDialogs.FileSystem;

/// <inheritdoc cref="IDialogStorageFolder"/>
public class DesktopDialogStorageFolder : DesktopDialogStorageItem, IDialogStorageFolder
{
    /// <summary>
    /// Returns file system information about the folder.
    /// </summary>
    public DirectoryInfo Info { get; }

    /// <summary>
    /// Initializes a new instance of DialogStorageFolder to expose a path.
    /// </summary>
    /// <param name="info">Information of the folder to wrap.</param>
    public DesktopDialogStorageFolder(DirectoryInfo info)
    {
        Info = info;
    }

    /// <summary>
    /// Initializes a new instance of DialogStorageFolder to expose a path.
    /// </summary>
    /// <param name="path">The path of the folder to get information for.</param>
    public DesktopDialogStorageFolder(string path)
        : this(new DirectoryInfo(path))
    {
    }

    /// <inheritdoc />
    protected override FileSystemInfo InfoBase => Info;

    /// <inheritdoc />
    protected override DirectoryInfo? Parent => Info.Parent;

    /// <inheritdoc />
    public async IAsyncEnumerable<IDialogStorageItem> GetItemsAsync()
    {
        foreach (var item in Info.EnumerateFileSystemInfos())
        {
            yield return item is FileInfo file ? new DesktopDialogStorageFile(file) : new DesktopDialogStorageFolder((DirectoryInfo)item);
        }
    }

    /// <inheritdoc />
    public Task<IDialogStorageFile?> GetFileAsync(string name)
    {
        var path = ChildPath(name);
        if (!File.Exists(path))
        {
            return Task.FromResult<IDialogStorageFile?>(null);
        }
        return Task.FromResult<IDialogStorageFile?>(new DesktopDialogStorageFile(path));
    }

    /// <inheritdoc />
    public Task<IDialogStorageFolder?> GetFolderAsync(string name)
    {
        var path = ChildPath(name);
        if (!Directory.Exists(path))
        {
            return Task.FromResult<IDialogStorageFolder?>(null);
        }
        return Task.FromResult<IDialogStorageFolder?>(new DesktopDialogStorageFolder(path));
    }

    /// <inheritdoc />
    public Task<IDialogStorageFile?> CreateFileAsync(string name)
    {
        var path = ChildPath(name);
        // File.Create keeps the file open until the stream is disposed.
        using var created = File.Create(path);
        return Task.FromResult<IDialogStorageFile?>(new DesktopDialogStorageFile(path));
    }

    /// <inheritdoc />
    public Task<IDialogStorageFolder?> CreateFolderAsync(string name)
    {
        var path = ChildPath(name);
        var created = Directory.CreateDirectory(path);
        return Task.FromResult<IDialogStorageFolder?>(new DesktopDialogStorageFolder(created));
    }

    // A child name must not redirect a lookup or a truncating create to another directory.
    private string ChildPath(string name)
    {
        if (string.IsNullOrEmpty(name) || name is "." or ".." || name.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
        {
            throw new ArgumentException("A single filename or folder name is required.", nameof(name));
        }
        return System.IO.Path.Combine(Info.FullName, name);
    }

    /// <inheritdoc />
    public override Task<IDialogStorageItem?> MoveAsync(IDialogStorageFolder destination)
    {
        if (destination is DesktopDialogStorageFolder storageFolder)
        {
            var newPath = System.IO.Path.Combine(storageFolder.Info.FullName, Info.Name);
            Info.MoveTo(newPath);
            return Task.FromResult<IDialogStorageItem?>(new DesktopDialogStorageFolder(newPath));
        }

        return Task.FromResult<IDialogStorageItem?>(null);
    }
}
