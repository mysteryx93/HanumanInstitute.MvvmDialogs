using Microsoft.Maui.Storage;

namespace HanumanInstitute.MvvmDialogs.Maui.Api;

// Preserves the read access granted by the native picker, including Android content URIs.
internal class PickerFile(FileResult file) : IDialogStorageFile
{
    public string Name => file.FileName;
    public Uri Path
    {
        get
        {
            var path = file.FullPath;
            return System.IO.Path.IsPathFullyQualified(path) ? new Uri(path) :
                Uri.TryCreate(path, UriKind.Absolute, out var uri) ? uri : new Uri(Name, UriKind.Relative);
        }
    }
    public string? LocalPath =>
        file.FullPath is { } path && System.IO.Path.IsPathFullyQualified(path) ? path : null;

    public Task<Stream> OpenReadAsync() => file.OpenReadAsync();

    public Task<Stream> OpenWriteAsync() =>
        Task.FromException<Stream>(new NotSupportedException("MAUI file selection grants read access."));

    public Task DeleteAsync() =>
        Task.FromException(new NotSupportedException("MAUI file selection grants read access."));

    public Task<IDialogStorageFolder?> GetParentAsync() => Task.FromResult<IDialogStorageFolder?>(null);

    public Task<IDialogStorageItem?> MoveAsync(IDialogStorageFolder destination) => Task.FromResult<IDialogStorageItem?>(null);

    public Task<DesktopDialogStorageItemProperties> GetBasicPropertiesAsync() =>
        LocalPath is { } path ? new DesktopDialogStorageFile(path).GetBasicPropertiesAsync() : Task.FromResult(new DesktopDialogStorageItemProperties());

    public void Dispose() { }
}
