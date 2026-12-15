using System.Linq;
using HanumanInstitute.MvvmDialogs.FileSystem;
#if !WINDOWS
using System.IO;
using Windows.Storage;
using Windows.Storage.Provider;
#endif

namespace MvvmDialogs.Samples.ViewModels;

/// <summary>
/// The File dialogs tab, which opens and saves files and selects folders.
/// </summary>
public partial class FileDialogsTabViewModel(IDialogService dialogs) : ReactiveObject
{
    private const string BrowserSampleLine = "MvvmDialogs Uno Gallery sample.";
    /// <summary>
    /// Gets or sets the main view model, which owns the dialogs that this tab opens.
    /// </summary>
    public INotifyPropertyChanged Owner { get; set; } = null!;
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

    [Reactive]
    public partial string Message { get; set; } = string.Empty;

    [Reactive]
    public partial bool AllowMultiple { get; set; }

    /// <summary>
    /// Gets or sets whether the pickers open in Documents.
    /// </summary>
    [Reactive]
    public partial bool StartInDocuments { get; set; }

    public bool CanStartInDocuments => OperatingSystem.IsWindows() || OperatingSystem.IsLinux() || OperatingSystem.IsMacOS();

    [Reactive]
    public partial bool ConfirmOverwrite { get; set; } = true;

    // Portable Uno pickers select one folder and ignore ShowOverwritePrompt.
#if WINDOWS
    public bool CanConfirmOverwrite => true;
    private const bool SupportsMultipleFolders = true;
#else
    public bool CanConfirmOverwrite => false;
    private const bool SupportsMultipleFolders = false;
#endif

    [Reactive]
    public partial bool PassOwner { get; set; } = true;

    public string MultipleSelectionLabel => SupportsMultipleFolders ? "Allow multi-select" : "Allow multiple files";

    public string SaveButtonText => OperatingSystem.IsBrowser() ? "Save sample text" : "Choose save location";

    private INotifyPropertyChanged? PickerOwner => PassOwner ? Owner : null;

    [ReactiveCommand]
    private async Task OpenAsync()
    {
        using var startFolder = GetStartFolder();
        var settings = new OpenFileDialogSettings
        {
            SuggestedStartLocation = startFolder,
            // The Windows App SDK exposes All Files as a separate choice.
            // Uno's portable picker combines extensions, so a wildcard can hide the other filters.
            Filters =
            [
                s_text, s_images, s_pdf, s_vapourSynth,
#if WINDOWS
                s_allFiles,
#endif
            ],
            SuggestedFileType = s_text,
            AllowMultiple = AllowMultiple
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

    // Open the ordinary save destination and write the browser sample.
    [ReactiveCommand]
    private async Task SaveAsync()
    {
        using var startFolder = GetStartFolder();
        var isBrowser = OperatingSystem.IsBrowser();
        var settings = new SaveFileDialogSettings
        {
            SuggestedStartLocation = startFolder,
            // Uno appends the chosen extension to the suggested name in download mode.
            SuggestedFileName = isBrowser ? "mvvmdialogs-browser-sample" : "example.txt",
            Filters = isBrowser ? [s_text] : [s_text, s_images, s_pdf, s_vapourSynth, s_allFiles],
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

#if !WINDOWS
        if (isBrowser && file is UnoDialogStorageFile browserFile)
        {
            await SaveBrowserSampleAsync(browserFile);
            return;
        }
#endif

        Message = $"Save destination: {file.Path}";
    }

#if !WINDOWS
    // Closes the writer before completing the provider's update and releases temporary download storage.
    private async Task SaveBrowserSampleAsync(UnoDialogStorageFile file)
    {
        var source = file.Source;
        var isDownload = source.Provider.Id == "wasmdownloadpicker";
        try
        {
            CachedFileManager.DeferUpdates(source);
            await using (var output = await file.OpenWriteAsync())
            {
                await BrowserSampleWriter.WriteAsync(output, BrowserSampleLine);
            }
            var status = await CachedFileManager.CompleteUpdatesAsync(source);
            Message = status == FileUpdateStatus.Complete
                ? isDownload ? $"Download requested for {file.Name}." : $"Saved {file.Name}."
                : $"The browser could not complete the save ({status}).";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            Message = error.Message;
        }
        finally
        {
            if (isDownload)
            {
                await source.DeleteAsync();
            }
        }
    }
#endif

    [ReactiveCommand]
    private async Task FolderAsync()
    {
        using var startFolder = GetStartFolder();
        var allowMultiple = SupportsMultipleFolders && AllowMultiple;
        var settings = new OpenFolderDialogSettings
        {
            Title = allowMultiple ? "Select folders" : "Select a folder",
            SuggestedStartLocation = startFolder,
            AllowMultiple = allowMultiple
        };
        var folders = await dialogs.ShowOpenFoldersDialogAsync(PickerOwner, settings);
        try
        {
            Message = folders.Count == 0 ? "Folder selection cancelled." : $"Selected: {string.Join(", ", folders.Select(x => x.Path))}";
        }
        finally
        {
            foreach (var folder in folders)
            {
                folder.Dispose();
            }
        }
    }

    // Resolve Documents on desktop when requested.
    private DesktopDialogStorageFolder? GetStartFolder() =>
        CanStartInDocuments && StartInDocuments &&
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) is { Length: > 0 } path
            ? new DesktopDialogStorageFolder(path)
            : null;
}
