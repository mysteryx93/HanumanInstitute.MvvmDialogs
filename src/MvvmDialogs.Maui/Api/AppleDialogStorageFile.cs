#if IOS || MACCATALYST
using Foundation;

namespace HanumanInstitute.MvvmDialogs.Maui.Api;

// Reads and writes a file under a folder granted by the Apple document picker.
internal class AppleDialogStorageFile(AppleStorageLocation location, bool canReplace = false) : IDialogStorageFile
{
    private readonly object _gate = new();
    private bool _disposed;
    private bool _canReplace = canReplace;

    public string Name => location.Name;

    public Uri Path => location.Path;

    public string? LocalPath => null;

    // Checks whether the selected folder contains the requested filename.
    // True when the file exists.
    internal Task<bool> ExistsAsync() => Task.Run(() =>
        Access(() => location.Access(File.Exists)));

    // Records authorization to replace the existing destination on write.
    internal void AllowReplacement() => _canReplace = true;

    public Task<Stream> OpenReadAsync() => Task.Run<Stream>(() =>
    {
        var stream = OpenTemporaryStream();
        try
        {
            Access(() => location.Read(path =>
            {
                using var source = File.OpenRead(path);
                source.CopyTo(stream);
                return true;
            }));
            stream.Position = 0;
            return stream;
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    });

    public Task<Stream> OpenWriteAsync()
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return Task.FromResult<Stream>(new AppleSaveStream(this));
        }
    }

    // Writes a completed stream while holding the provider's write coordination.
    // The temporary stream holding the new content.
    internal void Commit(Stream source) => Access(() => location.Write(NSFileCoordinatorWritingOptions.ForReplacing, path =>
    {
        var pending = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path)!, $".{Guid.NewGuid():N}.tmp");
        var output = File.Open(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            using (output)
            {
                source.CopyTo(output);
            }
            File.Move(pending, path, _canReplace);
            _canReplace = true;
        }
        finally
        {
            File.Delete(pending);
        }
        return true;
    }));

    public Task DeleteAsync() => Task.Run(() => Access(() => location.Write(NSFileCoordinatorWritingOptions.ForDeleting, path =>
    {
        File.Delete(path);
        return true;
    })));

    public Task<IDialogStorageFolder?> GetParentAsync() => Task.FromResult<IDialogStorageFolder?>(location.Parent is { } parent ? new AppleDialogStorageFolder(parent) : null);

    public Task<IDialogStorageItem?> MoveAsync(IDialogStorageFolder destination) => Task.FromResult<IDialogStorageItem?>(null);

    public Task<DesktopDialogStorageItemProperties> GetBasicPropertiesAsync() => Task.Run(() => Access(() => location.Read(path =>
    {
        var info = new FileInfo(path);
        return info.Exists ? new((ulong)info.Length, info.CreationTimeUtc, info.LastWriteTimeUtc) : new DesktopDialogStorageItemProperties();
    })));

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
        }
    }

    // Keeps the file alive for an operation and serializes writes through this wrapper.
    private T Access<T>(Func<T> operation)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return operation();
        }
    }

    // Spools provider content to a seekable stream that survives the coordinated read.
    private static FileStream OpenTemporaryStream() =>
        new(System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N")), FileMode.CreateNew,
            FileAccess.ReadWrite, FileShare.None, 4096, FileOptions.DeleteOnClose);
}
#endif
