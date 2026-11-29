namespace HanumanInstitute.MvvmDialogs.FileSystem;

/// <summary>
/// Manipulates folders and their contents, and provides information about them.
/// </summary>
public interface IDialogStorageFolder : IDialogStorageItem
{
    /// <summary>
    /// Gets the files and subfolders in the current folder.
    /// </summary>
    /// <exception cref="T:System.IO.DirectoryNotFoundException">The path encapsulated in the <see cref="T:System.IO.DirectoryInfo" /> object is invalid (for example, it is on an unmapped drive).</exception>
    /// <exception cref="T:System.Security.SecurityException">The caller does not have the required permission.</exception>
    /// <returns>When this method completes successfully, it returns a list of the files and folders in the current folder. Each item in the list is represented by an <see cref="IDialogStorageItem"/> implementation object.</returns>
    IAsyncEnumerable<IDialogStorageItem> GetItemsAsync();

    /// <summary>
    /// Gets the file the platform storage folder returns for this name.
    /// </summary>
    /// <param name="name">The name forwarded to the platform folder.</param>
    /// <returns>The file when the platform finds it, or null when it does not.</returns>
    Task<IDialogStorageFile?> GetFileAsync(string name);

    /// <summary>
    /// Gets the folder the platform storage folder returns for this name.
    /// </summary>
    /// <param name="name">The name forwarded to the platform folder.</param>
    /// <returns>The folder when the platform finds it, or null when it does not.</returns>
    Task<IDialogStorageFolder?> GetFolderAsync(string name);

    /// <summary>
    /// Creates a file with specified name as a child of the current storage folder.
    /// </summary>
    /// <param name="name">The display name</param>
    /// <returns>The created file, or null when the storage provider cannot create it.</returns>
    Task<IDialogStorageFile?> CreateFileAsync(string name);

    /// <summary>
    /// Creates a folder with specified name as a child of the current storage folder.
    /// </summary>
    /// <param name="name">The display name</param>
    /// <returns>The created folder, or null when the storage provider cannot create it.</returns>
    Task<IDialogStorageFolder?> CreateFolderAsync(string name);
}
