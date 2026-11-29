using HanumanInstitute.MvvmDialogs.FrameworkDialogs;
using HanumanInstitute.MvvmDialogs.WinUI.Navigation;

namespace HanumanInstitute.MvvmDialogs.WinUI.Api;

// Presents Windows App SDK file pickers.
internal static class FrameworkDialogsApi
{
    internal static Task<IReadOnlyList<IDialogStorageFile>> ShowOpenFileDialogAsync(NavigationRoot host, OpenFileDialogSettings settings) =>
        WindowsFilePicker.ShowOpenFileDialogAsync(host.Window.AppWindow.Id, settings);

    internal static Task<IDialogStorageFile?> ShowSaveFileDialogAsync(NavigationRoot host, SaveFileDialogSettings settings) =>
        WindowsFilePicker.ShowSaveFileDialogAsync(host.Window.AppWindow.Id, settings);

    internal static Task<IReadOnlyList<IDialogStorageFolder>> ShowOpenFolderDialogAsync(NavigationRoot host, OpenFolderDialogSettings settings) =>
        WindowsFilePicker.ShowOpenFolderDialogAsync(host.Window.AppWindow.Id, settings);
}
