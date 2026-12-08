namespace HanumanInstitute.MvvmDialogs.FileSystem;

/// <inheritdoc cref="IDialogStorageFile"/>
public class DesktopDialogStorageFile : DesktopDialogStorageItem, IDialogStorageFile
{
    /// <summary>
    /// Returns file system information about the file.
    /// </summary>
    public FileInfo Info { get; }

    /// <summary>
    /// Initializes a new instance of DesktopDialogStorageFile to expose a path.
    /// </summary>
    /// <param name="info">Information of the file to wrap.</param>
    public DesktopDialogStorageFile(FileInfo info)
    {
        Info = info;
    }

    /// <summary>
    /// Initializes a new instance of DesktopDialogStorageFile to expose a path.
    /// </summary>
    /// <param name="path">The path of the file to get information for.</param>
    public DesktopDialogStorageFile(string path)
        : this(new FileInfo(path))
    {
    }

    /// <inheritdoc />
    protected override FileSystemInfo InfoBase => Info;

    /// <inheritdoc />
    protected override DirectoryInfo? Parent => Info.Directory;

    /// <inheritdoc />
    public Task<Stream> OpenReadAsync() => Task.Run<Stream>(() => File.OpenRead(Info.FullName));

    /// <inheritdoc />
    public Task<Stream> OpenWriteAsync() =>
        Task.Run<Stream>(() => File.Open(Info.FullName, FileMode.Create, FileAccess.Write, FileShare.None));

    /// <inheritdoc />
    public override Task<IDialogStorageItem?> MoveAsync(IDialogStorageFolder destination)
    {
        if (destination is DesktopDialogStorageFolder storageFolder)
        {
            var newPath = System.IO.Path.Combine(storageFolder.Info.FullName, Info.Name);
            Info.MoveTo(newPath);
            return Task.FromResult<IDialogStorageItem?>(new DesktopDialogStorageFile(newPath));
        }
        return Task.FromResult<IDialogStorageItem?>(null);
    }
}
