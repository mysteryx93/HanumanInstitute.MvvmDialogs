using Microsoft.Maui.Storage;

namespace HanumanInstitute.MvvmDialogs.Maui.Api;

/// <summary>
/// Adapts a MAUI picker result to a read-only dialog storage file.
/// Reading uses the access granted by the picker, including Android content URIs.
/// </summary>
/// <param name="file">The file returned by the MAUI picker.</param>
public partial class PickerFile(FileResult file) : IDialogStorageFile
{
    /// <inheritdoc />
    public string Name => file.FileName;

    /// <inheritdoc />
    public Uri Path
    {
        get
        {
            var path = file.FullPath;
            return System.IO.Path.IsPathFullyQualified(path) ? new Uri(path) :
                Uri.TryCreate(path, UriKind.Absolute, out var uri) ? uri : new Uri(Name, UriKind.Relative);
        }
    }

    /// <inheritdoc />
    public string? LocalPath =>
        file.FullPath is { } path && System.IO.Path.IsPathFullyQualified(path) ? path : null;

    /// <inheritdoc />
    public Task<Stream> OpenReadAsync() => file.OpenReadAsync();

    /// <inheritdoc />
    /// <exception cref="NotSupportedException">The picker grants read access only.</exception>
    public Task<Stream> OpenWriteAsync() =>
        Task.FromException<Stream>(new NotSupportedException("MAUI file selection grants read access."));

    /// <inheritdoc />
    /// <exception cref="NotSupportedException">The picker grants read access only.</exception>
    public Task DeleteAsync() =>
        Task.FromException(new NotSupportedException("MAUI file selection grants read access."));

    /// <inheritdoc />
    public Task<IDialogStorageFolder?> GetParentAsync() => Task.FromResult<IDialogStorageFolder?>(null);

    /// <inheritdoc />
    public Task<IDialogStorageItem?> MoveAsync(IDialogStorageFolder destination) => Task.FromResult<IDialogStorageItem?>(null);

    /// <inheritdoc />
    public Task<DesktopDialogStorageItemProperties> GetBasicPropertiesAsync() =>
        LocalPath is { } path ? new DesktopDialogStorageFile(path).GetBasicPropertiesAsync() : Task.FromResult(new DesktopDialogStorageItemProperties());

    /// <inheritdoc />
    public void Dispose() { }
}
