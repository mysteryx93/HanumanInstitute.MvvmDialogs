using HanumanInstitute.MvvmDialogs.FrameworkDialogs;
using HanumanInstitute.MvvmDialogs.WinUI.Navigation;

namespace HanumanInstitute.MvvmDialogs.WinUI.Api;

// Presents Windows App SDK file pickers.
internal static class FrameworkDialogsApi
{
    internal static Task<IReadOnlyList<IDialogStorageFile>> ShowOpenFileDialogAsync(NavigationManager host, OpenFileDialogSettings settings) =>
        WindowsFilePicker.ShowOpenFileDialogAsync(GetWindowId(host), settings);

    internal static Task<IDialogStorageFile?> ShowSaveFileDialogAsync(NavigationManager host, SaveFileDialogSettings settings) =>
        WindowsFilePicker.ShowSaveFileDialogAsync(GetWindowId(host), settings);

    internal static Task<IReadOnlyList<IDialogStorageFolder>> ShowOpenFolderDialogAsync(NavigationManager host, OpenFolderDialogSettings settings) =>
        WindowsFilePicker.ShowOpenFolderDialogAsync(GetWindowId(host), settings);

    private static Microsoft.UI.WindowId GetWindowId(NavigationManager host) =>
        (host.Window ?? throw new InvalidOperationException("The owner's window is closed.")).AppWindow.Id;
}
