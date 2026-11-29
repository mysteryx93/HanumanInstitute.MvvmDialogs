using HanumanInstitute.MvvmDialogs.FrameworkDialogs;
#if WINDOWS
using Microsoft.UI;
using NativeWindow = Microsoft.UI.Xaml.Window;
#else
using Microsoft.Maui.Storage;
#endif

namespace HanumanInstitute.MvvmDialogs.Maui.Api;

// Maps common settings and results onto the native MAUI dialog APIs.
internal static class FrameworkDialogsApi
{
    internal static async Task<bool?> ShowMessageBoxAsync(Page owner, MessageBoxSettings settings, FlowDirection direction)
    {
        switch (settings.Button)
        {
            case MessageBoxButton.Ok:
                await owner.DisplayAlertAsync(settings.Title, settings.Content, "OK", direction);
                return true;
            case MessageBoxButton.OkCancel:
                return await owner.DisplayAlertAsync(settings.Title, settings.Content, "OK", "Cancel", direction) ? true : null;
            default:
                var cancel = settings.Button == MessageBoxButton.YesNoCancel ? "Cancel" : null;
                var answer = await owner.DisplayActionSheetAsync(
                    string.IsNullOrEmpty(settings.Title) ? settings.Content : $"{settings.Title}{Environment.NewLine}{settings.Content}",
                    cancel,
                    null,
                    direction,
                    "Yes",
                    "No");
                return answer == "Yes" ? true : answer == "No" ? false : null;
        }
    }

#if WINDOWS
    internal static Task<IReadOnlyList<IDialogStorageFile>> ShowOpenFileDialogAsync(Window window, OpenFileDialogSettings settings) =>
        WindowsFilePicker.ShowOpenFileDialogAsync(GetWindowId(window), settings);

    internal static Task<IDialogStorageFile?> ShowSaveFileDialogAsync(Window window, SaveFileDialogSettings settings) =>
        WindowsFilePicker.ShowSaveFileDialogAsync(GetWindowId(window), settings);

    internal static Task<IReadOnlyList<IDialogStorageFolder>> ShowOpenFolderDialogAsync(Window window, OpenFolderDialogSettings settings) =>
        WindowsFilePicker.ShowOpenFolderDialogAsync(GetWindowId(window), settings);

    // The dialog presenter waits until the owning MAUI window has been created.
    private static WindowId GetWindowId(Window window) => window.Handler?.PlatformView is NativeWindow native
        ? native.AppWindow.Id
        : throw new InvalidOperationException("The picker requires an open MAUI window.");
#else
    internal static async Task<IReadOnlyList<IDialogStorageFile>> ShowOpenFileDialogAsync(OpenFileDialogSettings settings, FilePickerFileType? fileTypes)
    {
        settings.SelectedFileType = null;
        var options = new PickOptions
        {
            PickerTitle = settings.Title,
            FileTypes = fileTypes
        };
        if (settings.AllowMultiple == true)
        {
            var files = await FilePicker.Default.PickMultipleAsync(options);
            return files?.Select(file => (IDialogStorageFile)new PickerFile(file)).ToArray() ?? [];
        }

        var file = await FilePicker.Default.PickAsync(options);
        return file == null ? [] : [new PickerFile(file)];
    }
#endif
}
