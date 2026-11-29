using System.Linq;
using HanumanInstitute.MvvmDialogs.FileSystem;

namespace WpfGallery.ViewModels;

/// <summary>
/// Demonstrates standard WPF file and folder pickers.
/// </summary>
public partial class FileDialogsTabViewModel(IDialogService dialogs) : ReactiveObject
{
    internal INotifyPropertyChanged Owner { get; set; } = null!;
    private static readonly FileFilter s_text = new("Text files", "txt");
    private static readonly FileFilter s_images = new("Images", ["png", "jpg", "jpeg"]);
    private static readonly FileFilter s_pdf = new("PDF files", "pdf");
    private static readonly FileFilter s_vapourSynth = new("VapourSynth Script", "vpy");
    private static readonly FileFilter s_allFiles = new("All Files", "*");

    [Reactive]
    public partial string Message { get; set; } = string.Empty;

    [Reactive]
    public partial bool AllowMultiple { get; set; }

    [Reactive]
    public partial bool StartInDocuments { get; set; }

    [Reactive]
    public partial bool ConfirmOverwrite { get; set; } = true;

    [Reactive]
    public partial bool PassOwner { get; set; } = true;

    [Reactive]
    public partial bool Synchronous { get; set; }

    private INotifyPropertyChanged? PickerOwner => PassOwner ? Owner : null;

    [ReactiveCommand]
    private async Task OpenAsync()
    {
        using var startFolder = GetStartFolder();
        var settings = new OpenFileDialogSettings
        {
            SuggestedStartLocation = startFolder,
            SuggestedFileName = "example.txt",
            Filters = [s_text, s_images, s_pdf, s_vapourSynth, s_allFiles],
            SuggestedFileType = s_text,
            AllowMultiple = AllowMultiple
        };
        var files = Synchronous ? dialogs.ShowOpenFilesDialog(PickerOwner, settings) : await dialogs.ShowOpenFilesDialogAsync(PickerOwner, settings);
        try
        {
            Message = files.Count == 0
                ? "Open cancelled."
                : $"Selected: {string.Join(", ", files.Select(file => file.Path))} · Filter: {settings.SelectedFileType?.Name ?? "unavailable"}";
        }
        finally
        {
            foreach (var file in files)
            {
                file.Dispose();
            }
        }
    }

    [ReactiveCommand]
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
        using var file = Synchronous ? dialogs.ShowSaveFileDialog(PickerOwner, settings) : await dialogs.ShowSaveFileDialogAsync(PickerOwner, settings);
        if (file == null)
        {
            Message = "Save cancelled.";
            return;
        }
        Message = $"Save destination: {file.Path} · Filter: {settings.SelectedFileType?.Name ?? "unavailable"}";
    }

    [ReactiveCommand]
    private async Task FolderAsync()
    {
        using var startFolder = GetStartFolder();
        var settings = new OpenFolderDialogSettings
        {
            Title = AllowMultiple ? "Select folders" : "Select a folder",
            SuggestedStartLocation = startFolder,
            AllowMultiple = AllowMultiple
        };
        var folders = Synchronous ? dialogs.ShowOpenFoldersDialog(PickerOwner, settings) : await dialogs.ShowOpenFoldersDialogAsync(PickerOwner, settings);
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

    private DesktopDialogStorageFolder? GetStartFolder() =>
        StartInDocuments ? new DesktopDialogStorageFolder(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)) : null;
}
