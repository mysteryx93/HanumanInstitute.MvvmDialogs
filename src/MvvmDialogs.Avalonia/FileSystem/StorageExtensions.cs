namespace HanumanInstitute.MvvmDialogs.Avalonia;

/// <summary>
/// Provides extension methods to convert between Avalonia and MvvmDialog storage file/folder types.
/// </summary>
public static class StorageExtensions
{
    /// <summary>
    /// Converts an Avalonia <see cref="IStorageFile"/> into a MvvmDialogs <see cref="IDialogStorageFile"/>. 
    /// </summary>
    /// <param name="item">The Avalonia storage object to convert.</param>
    /// <returns>A MvvmDialogs storage object.</returns>
    public static IDialogStorageFile ToDialog(this IStorageFile item) => new AvaloniaDialogStorageFile(item);

    /// <summary>
    /// Converts an Avalonia <see cref="IStorageFolder"/> into a MvvmDialogs <see cref="IDialogStorageFolder"/>.
    /// </summary>
    /// <param name="item">The Avalonia storage object to convert.</param>
    /// <returns>A MvvmDialogs storage object.</returns>
    public static IDialogStorageFolder ToDialog(this IStorageFolder item) => new AvaloniaDialogStorageFolder(item);
}
