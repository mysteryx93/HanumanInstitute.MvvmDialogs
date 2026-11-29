using System.Linq;
using HanumanInstitute.MvvmDialogs.FileSystem;

namespace WinUIGallery.ViewModels;

/// <summary>
/// Demonstrates WinUI file and folder pickers.
/// </summary>
public partial class FileDialogsTabViewModel(IDialogService dialogs) : ObservableObject
{
    internal INotifyPropertyChanged Owner { get; set; } = null!;
    private static readonly FileFilter s_text = new("Text files", "txt");
    private static readonly FileFilter s_images = new(
        "Images",
        new[]
        {
            "png", "jpg", "jpeg"
        });
    private static readonly FileFilter s_pdf = new("PDF files", "pdf");
    private static readonly FileFilter s_vapourSynth = new("VapourSynth Script", "vpy");
    private static readonly FileFilter s_allFiles = new("All Files", "*");

    [ObservableProperty]
    public partial string Message { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool AllowMultiple { get; set; }

    [ObservableProperty]
    public partial bool StartInDocuments { get; set; }

    [ObservableProperty]
    public partial bool ConfirmOverwrite { get; set; } = true;

    [ObservableProperty]
    public partial bool PassOwner { get; set; } = true;

    private INotifyPropertyChanged? PickerOwner => PassOwner ? Owner : null;

    [RelayCommand]
    private async Task OpenAsync()
    {
        using var startFolder = GetStartFolder();
        var settings = new OpenFileDialogSettings
        {
            SuggestedStartLocation = startFolder,
            Filters = [s_text, s_images, s_pdf, s_vapourSynth, s_allFiles],
            SuggestedFileType = s_text,
            AllowMultiple = AllowMultiple
        };
        var files = await dialogs.ShowOpenFilesDialogAsync(PickerOwner, settings);
        try
        {
            Message = files.Count == 0 ? "Open cancelled." : $"Selected: {string.Join(", ", files.Select(file => file.Path))}";
        }
        finally
        {
            foreach (var file in files)
            {
                file.Dispose();
            }
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        using var startFolder = GetStartFolder();
        var settings = new SaveFileDialogSettings
        {
            SuggestedStartLocation = startFolder,
            SuggestedFileName = "example.txt",
            Filters = [s_text, s_images, s_pdf, s_vapourSynth, s_allFiles],
            SuggestedFileType = s_text,
            DefaultExtension = ".txt",
            ShowOverwritePrompt = ConfirmOverwrite
        };
        using var file = await dialogs.ShowSaveFileDialogAsync(PickerOwner, settings);
        if (file == null)
        {
            Message = "Save cancelled.";
            return;
        }
        Message = $"Save destination: {file.Path}";
    }

    [RelayCommand]
    private async Task FolderAsync()
    {
        using var startFolder = GetStartFolder();
        var settings = new OpenFolderDialogSettings
        {
            Title = AllowMultiple ? "Select folders" : "Select a folder",
            SuggestedStartLocation = startFolder,
            AllowMultiple = AllowMultiple
        };
        var folders = await dialogs.ShowOpenFoldersDialogAsync(PickerOwner, settings);
        try
        {
            Message = folders.Count == 0 ? "Folder selection cancelled." : $"Selected: {string.Join(", ", folders.Select(folder => folder.Path))}";
        }
        finally
        {
            foreach (var folder in folders)
            {
                folder.Dispose();
            }
        }
    }

    // Resolve Documents only when the user requests it.
    private DesktopDialogStorageFolder? GetStartFolder() =>
        StartInDocuments && Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) is { Length: > 0 } path
            ? new DesktopDialogStorageFolder(path)
            : null;
}
