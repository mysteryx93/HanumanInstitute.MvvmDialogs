using Microsoft.UI;
using Microsoft.Windows.Storage.Pickers;

namespace HanumanInstitute.MvvmDialogs.FrameworkDialogs;

// Maps picker settings and path results for Windows App SDK hosts.
internal static class WindowsFilePicker
{
    internal static async Task<IReadOnlyList<IDialogStorageFile>> ShowOpenFileDialogAsync(WindowId window, OpenFileDialogSettings settings)
    {
        var picker = new FileOpenPicker(window)
        {
            Title = settings.Title
        };
        if (settings.SuggestedStartLocation?.LocalPath is { Length: > 0 } path)
        {
            picker.SuggestedFolder = path;
        }
        picker.InitialFileTypeIndex = SetChoices(picker.FileTypeChoices, settings);
        if (settings.AllowMultiple == true)
        {
            var files = await picker.PickMultipleFilesAsync();
            return files.Select(file => (IDialogStorageFile)new DesktopDialogStorageFile(file.Path)).ToArray();
        }
        var file = await picker.PickSingleFileAsync();
        return file == null
            ? Array.Empty<IDialogStorageFile>()
            : new[]
            {
                new DesktopDialogStorageFile(file.Path)
            };
    }

    internal static async Task<IDialogStorageFile?> ShowSaveFileDialogAsync(WindowId window, SaveFileDialogSettings settings)
    {
        var picker = new FileSavePicker(window)
        {
            Title = settings.Title,
            SuggestedFileName = settings.SuggestedFileName
        };
        if (settings.DefaultExtension is { Length: > 0 } ext)
        {
            picker.DefaultFileExtension = "." + ext.TrimStart('.');
        }
        if (settings.SuggestedStartLocation?.LocalPath is { Length: > 0 } path)
        {
            picker.SuggestedFolder = path;
        }
        if (settings.ShowOverwritePrompt.HasValue)
        {
            picker.ShowOverwritePrompt = settings.ShowOverwritePrompt.Value;
        }
        picker.InitialFileTypeIndex = SetChoices(picker.FileTypeChoices, settings);
        var file = await picker.PickSaveFileAsync();
        return file == null ? null : new DesktopDialogStorageFile(file.Path);
    }

    internal static async Task<IReadOnlyList<IDialogStorageFolder>> ShowOpenFolderDialogAsync(WindowId window, OpenFolderDialogSettings settings)
    {
        var picker = new FolderPicker(window)
        {
            Title = settings.Title
        };
        if (settings.SuggestedStartLocation?.LocalPath is { Length: > 0 } path)
        {
            picker.SuggestedFolder = path;
        }
        if (settings.AllowMultiple != false)
        {
            var folders = await picker.PickMultipleFoldersAsync();
            return folders.Select(folder => (IDialogStorageFolder)new DesktopDialogStorageFolder(folder.Path)).ToArray();
        }
        var folder = await picker.PickSingleFolderAsync();
        return folder == null
            ? Array.Empty<IDialogStorageFolder>()
            : new[]
            {
                new DesktopDialogStorageFolder(folder.Path)
            };
    }

    // The Windows picker reports paths only. Clear the last selection and use the suggested type for the initial choice.
    private static int SetChoices(IDictionary<string, IList<string>> choices, FileDialogSettings settings)
    {
        settings.SelectedFileType = null;
        var suggested = settings.SuggestedFileType?.IndexIn(settings.Filters) ?? -1;
        string? selectedName = null;
        for (var i = 0; i < settings.Filters.Count; i++)
        {
            var filter = settings.Filters[i];
            if (filter.Extensions is not { Count: > 0 } extensions)
            {
                continue;
            }
            var types = extensions.Select(ext => ext == "*" ? "*" : "." + ext.TrimStart('.')).ToList();
            var name = filter.AddPickerChoice(choices, types);
            if (i == suggested)
            {
                selectedName = name;
            }
        }
        return selectedName == null ? -1 : choices.Keys.ToList().IndexOf(selectedName);
    }
}
