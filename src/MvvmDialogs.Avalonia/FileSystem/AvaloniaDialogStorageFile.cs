using System.IO;

namespace HanumanInstitute.MvvmDialogs.Avalonia;

/// <inheritdoc cref="IDialogStorageFile"/>
public class AvaloniaDialogStorageFile : AvaloniaDialogStorageItem, IDialogStorageFile
{
    /// <summary>
    /// Returns the Avalonia object source that was passed to the constructor. 
    /// </summary>
    public IStorageFile Source { get; }

    /// <summary>
    /// Initializes a new instance of DialogStorageFile as a bridge to specified Avalonia IStorageFile.
    /// </summary>
    /// <param name="item">An Avalonia IStorageFile from which to get the values.</param>
    public AvaloniaDialogStorageFile(IStorageFile item)
        : base(item)
    {
        Source = item;
    }

    /// <inheritdoc />
    public Task<Stream> OpenReadAsync() => Source.OpenReadAsync();

    /// <inheritdoc />
    public async Task<Stream> OpenWriteAsync()
    {
        var stream = await Source.OpenWriteAsync();
        // Sequential writers use the platform's replacement mode.
        if (!stream.CanSeek)
        {
            return stream;
        }

        try
        {
            if (stream.Length != 0)
            {
                stream.SetLength(0);
            }
            if (stream.Position != 0)
            {
                stream.Position = 0;
            }
            return stream;
        }
        catch
        {
            await stream.DisposeAsync();
            throw;
        }
    }
}
