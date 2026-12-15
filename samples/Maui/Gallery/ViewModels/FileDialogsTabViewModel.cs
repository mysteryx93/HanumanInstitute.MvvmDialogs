using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HanumanInstitute.MvvmDialogs.FileSystem;

namespace MauiGallery.ViewModels;

/// <summary>
/// The File dialogs tab, which opens and saves files and selects folders.
/// </summary>
public partial class FileDialogsTabViewModel(IDialogService dialogs) : ReactiveObject
{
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

    /// <summary>
    /// Gets or sets the main view model, which owns the dialogs that this tab opens.
    /// </summary>
    public INotifyPropertyChanged Owner { get; set; } = null!;

    [Reactive]
    public partial string Message { get; set; } = string.Empty;

    [Reactive]
    public partial bool AllowMultiple { get; set; }

    /// <summary>
    /// Gets or sets whether the pickers open in Documents.
    /// </summary>
    [Reactive]
    public partial bool StartInDocuments { get; set; }

    public bool CanStartInDocuments => OperatingSystem.IsWindows();

    [Reactive]
    public partial bool PassOwner { get; set; } = true;

    public bool CanUseSaveAndFolderPickers =>
#if MVVMDIALOGS_NATIVE_PICKERS
        OperatingSystem.IsWindows() || OperatingSystem.IsAndroid() || OperatingSystem.IsIOS() || OperatingSystem.IsMacCatalyst();
#else
        OperatingSystem.IsWindows();
#endif

    private INotifyPropertyChanged? PickerOwner => PassOwner ? Owner : null;

    [ReactiveCommand]
    private async Task OpenAsync()
    {
        using var startFolder = GetStartFolder();
        var settings = new OpenFileDialogSettings
        {
            Title = "Open file",
            SuggestedStartLocation = startFolder,
            AllowMultiple = AllowMultiple,
            // The wildcard makes MAUI's non-Windows picker ignore the registered types.
            Filters = OperatingSystem.IsWindows()
                ? [s_text, s_images, s_pdf, s_vapourSynth, s_allFiles]
                : [s_text, s_images, s_pdf, s_vapourSynth],
            SuggestedFileType = s_text
        };
        var files = await dialogs.ShowOpenFilesDialogAsync(PickerOwner, settings);
        try
        {
            Message = files.Count == 0 ? "Open cancelled." : $"Selected: {string.Join(", ", files.Select(x => x.Path))}";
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
            Title = "Save sample text",
            SuggestedStartLocation = startFolder,
            SuggestedFileName = "example.txt",
            DefaultExtension = ".txt",
            Filters = [s_text],
            SuggestedFileType = s_text
        };
        try
        {
            using var file = await dialogs.ShowSaveFileDialogAsync(PickerOwner, settings);
            if (file == null)
            {
                Message = "Save cancelled.";
                return;
            }

            var name = file.Name;
            if (!name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
            {
                Message = "Choose a filename ending in .txt.";
                return;
            }

            await using (var stream = await file.OpenWriteAsync())
            {
                await stream.WriteAsync(Encoding.UTF8.GetBytes("Saved from the MAUI Gallery."));
            }
            Message = $"Saved: {name}";
        }
        catch (OperationCanceledException)
        {
            Message = "Save cancelled.";
        }
        catch (Exception error)
        {
            Message = $"Could not save sample text: {error.Message}";
        }
    }

    [ReactiveCommand]
    private async Task FolderAsync()
    {
        using var startFolder = GetStartFolder();
        try
        {
            using var folder = await dialogs.ShowOpenFolderDialogAsync(
                PickerOwner,
                new()
                {
                    Title = "Select a folder",
                    SuggestedStartLocation = startFolder
                });
            if (folder == null)
            {
                Message = "Folder selection cancelled.";
                return;
            }
            var names = new List<string>();
            await foreach (var child in folder.GetItemsAsync())
            {
                using var item = child;
                names.Add(item.Name);
                if (names.Count == 3)
                {
                    break;
                }
            }
            Message = names.Count == 0
                ? $"Selected {folder.Name}. This folder is empty."
                : $"Selected {folder.Name}. Items: {string.Join(", ", names)}";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Message = $"Could not open the folder: {error.Message}";
        }
    }

    // Resolve Documents only for the Windows picker and when the user requests it.
    private DesktopDialogStorageFolder? GetStartFolder() =>
        CanStartInDocuments && StartInDocuments &&
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) is { Length: > 0 } path
            ? new DesktopDialogStorageFolder(path)
            : null;
}
