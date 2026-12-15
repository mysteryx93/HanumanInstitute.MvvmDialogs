using System.IO;
using Windows.Storage;

namespace HanumanInstitute.MvvmDialogs.WinUI;

/// <inheritdoc />
public class UnoDialogStorageFile(StorageFile file) : UnoDialogStorageItem(file), IDialogStorageFile
{
    /// <summary>
    /// Gets the native Uno file backing the selection.
    /// </summary>
    public StorageFile Source => file;

    /// <inheritdoc />
    public async Task<Stream> OpenReadAsync() => (await file.OpenAsync(FileAccessMode.Read)).AsStreamForRead();
    /// <inheritdoc />
    public async Task<Stream> OpenWriteAsync()
    {
        var stream = await file.OpenAsync(FileAccessMode.ReadWrite);
        try
        {
            if (stream.Size != 0)
            {
                stream.Size = 0;
            }
            return stream.AsStreamForWrite();
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    /// <inheritdoc />
    public override async Task<IDialogStorageItem?> MoveAsync(IDialogStorageFolder destination)
    {
        if (destination is not UnoDialogStorageFolder folder)
        {
            return null;
        }

        var name = Name;
        await file.MoveAsync(folder.Source);
        return await folder.GetFileAsync(name);
    }
}
