namespace HanumanInstitute.MvvmDialogs.FileSystem;

/// <summary>
/// Represents a file. Provides information about the file and its contents, and ways to manipulate them.
/// </summary>
public interface IDialogStorageFile : IDialogStorageItem
{
    /// <summary>
    /// Opens a stream for read access.
    /// </summary>
    Task<Stream> OpenReadAsync();

    /// <summary>
    /// Opens a writable stream for replacing the file contents.
    /// Write the complete contents and dispose the stream to finish the save.
    /// </summary>
    Task<Stream> OpenWriteAsync();
}
