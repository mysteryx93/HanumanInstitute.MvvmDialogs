using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;
using Avalonia.Platform.Storage;
using HanumanInstitute.MvvmDialogs.FileSystem;
using MvvmDialogs.Samples;
using ReactiveUI.Binding;

namespace AvaloniaGallery.ViewModels;

/// <summary>
/// Supplies the gallery's pickers tab.
/// </summary>
public partial class FileDialogsTabViewModel : ReactiveObject
{
    private const string BrowserSampleLine = "MvvmDialogs Avalonia Gallery sample.";
    private readonly IDialogService _dialogs;

    internal MainViewModel Owner { get; set; } = null!;

    public FileDialogsTabViewModel(IDialogService dialogs)
    {
        _dialogs = dialogs;
        OpenFile = ReactiveCommand.CreateFromTask(() => RunAsync(OpenFileAsync));
        SaveFile = ReactiveCommand.CreateFromTask(() => RunAsync(SaveFileAsync));
        SelectFolder = ReactiveCommand.CreateFromTask(() => RunAsync(OpenFolderAsync));
        Bookmark = ReactiveCommand.CreateFromTask(() => RunBookmarkAsync(PickBookmarkAsync));
        ShowBookmarkSize = ReactiveCommand.CreateFromTask(
            () => RunBookmarkAsync(ShowBookmarkSizeAsync),
            this.WhenAnyValue(x => x.BookmarkName, (string? name) => name != null));
    }

    private static readonly FileFilter s_text = new("Text files", "txt");
    private static readonly FileFilter s_images = new("Images", ["png", "jpg", "jpeg"]);
    private static readonly FileFilter s_pdf = new("PDF files", "pdf");
    private static readonly FileFilter s_vapourSynth = new("VapourSynth Script", "vpy");
    private static readonly FileFilter s_allFiles = new("All Files", "*");

    private bool _closed;
    private string? _bookmarkToken;

    [Reactive]
    public partial string Message { get; set; } = string.Empty;

    [Reactive]
    public partial string? BookmarkName { get; internal set; }

    [Reactive]
    public partial bool IsBookmarkBusy { get; private set; }

    [Reactive]
    public partial bool AllowMultiple { get; set; }

    [Reactive]
    public partial bool StartInDocuments { get; set; }

    public RxCommandVoid OpenFile { get; }

    /// <summary>
    /// Labels the browser example with the action it performs.
    /// </summary>
    public string SaveButtonText => OperatingSystem.IsBrowser() ? "Save sample text" : "Choose save location";

    public RxCommandVoid SaveFile { get; }

    public RxCommandVoid SelectFolder { get; }
    public RxCommandVoid Bookmark { get; }
    public RxCommandVoid ShowBookmarkSize { get; }

    public async void OnClosed()
    {
        _closed = true;
        if (!IsBookmarkBusy)
        {
            await RunAsync(ReleaseBookmarkAsync);
        }
    }

    private IStorageProvider? Storage => field ??= _dialogs.GetTopLevel(Owner)?.StorageProvider;

    private static bool IsMobile => OperatingSystem.IsAndroid() || OperatingSystem.IsIOS();

    private async Task OpenFileAsync()
    {
        var storage = Storage;
        if (storage?.CanOpen != true)
        {
            Message = "This host does not support opening files.";
            return;
        }

        using var startFolder = await GetStartFolderAsync(storage);
        var settings = new OpenFileDialogSettings
        {
            SuggestedStartLocation = startFolder,
            // Mobile pickers combine file types into one filter.
            Filters = IsMobile ? [s_text, s_images, s_pdf, s_vapourSynth] : [s_text, s_images, s_pdf, s_vapourSynth, s_allFiles],
            SuggestedFileType = s_text,
            AllowMultiple = AllowMultiple
        };
        var files = await _dialogs.ShowOpenFilesDialogAsync(Owner, settings);
        try
        {
            Message = files.Count == 0 ? "Open cancelled." : $"{FormatItems(files)} · Filter: {settings.SelectedFileType?.Name ?? "unavailable"}";
        }
        finally
        {
            foreach (var file in files)
            {
                file.Dispose();
            }
        }
    }

    private async Task SaveFileAsync()
    {
        var storage = Storage;
        if (storage?.CanSave != true)
        {
            Message = "This host does not support saving files.";
            return;
        }

        using var startFolder = await GetStartFolderAsync(storage);
        var settings = new SaveFileDialogSettings
        {
            SuggestedStartLocation = startFolder,
            SuggestedFileName = OperatingSystem.IsBrowser() ? "mvvmdialogs-browser-sample.txt" : "example.txt",
            Filters = OperatingSystem.IsBrowser() ? [s_text]
                : IsMobile ? [s_text, s_images, s_pdf, s_vapourSynth]
                : [s_text, s_images, s_pdf, s_vapourSynth, s_allFiles],
            SuggestedFileType = s_text
        };
        using var file = await _dialogs.ShowSaveFileDialogAsync(Owner, settings);
        if (file == null)
        {
            Message = "Save cancelled.";
            return;
        }

        if (OperatingSystem.IsBrowser())
        {
            await using (var output = await file.OpenWriteAsync())
            {
                await BrowserSampleWriter.WriteAsync(output, BrowserSampleLine);
            }
            Message = $"Submitted {file.Name} to the browser.";
            return;
        }

        Message = $"Save destination: {file.Path} · Filter: {settings.SelectedFileType?.Name ?? "unavailable"}";
    }

    private async Task OpenFolderAsync()
    {
        var storage = Storage;
        if (storage?.CanPickFolder != true)
        {
            Message = "This host does not support folder selection.";
            return;
        }

        using var startFolder = await GetStartFolderAsync(storage);
        var settings = new OpenFolderDialogSettings
        {
            Title = "Select a folder",
            SuggestedStartLocation = startFolder,
            AllowMultiple = AllowMultiple
        };
        var folders = await _dialogs.ShowOpenFoldersDialogAsync(Owner, settings);
        try
        {
            Message = folders.Count == 0 ? "Folder selection cancelled." : FormatItems(folders);
        }
        finally
        {
            foreach (var folder in folders) { folder.Dispose(); }
        }
    }

    private async Task<IDialogStorageFolder?> GetStartFolderAsync(IStorageProvider storage) =>
        StartInDocuments ? (await storage.TryGetWellKnownFolderAsync(WellKnownFolder.Documents))?.ToDialog() : null;

    // A cancelled picker keeps the current bookmark. A new selection replaces it.
    private async Task PickBookmarkAsync()
    {
        var storage = Storage;
        if (storage?.CanOpen != true)
        {
            Message = "This host does not support opening files.";
            return;
        }

        using var startFolder = await GetStartFolderAsync(storage);
        using var file = await _dialogs.ShowOpenFileDialogAsync(
            Owner,
            new()
            {
                Title = "Choose a file to bookmark",
                SuggestedStartLocation = startFolder
            });
        if (file == null || _closed)
        {
            Message = "Open cancelled.";
            return;
        }

        if (file is not AvaloniaDialogStorageItem { CanBookmark: true } item)
        {
            Message = "This file provider does not support bookmarks for the selected file.";
            return;
        }

        var name = file.Name;
        string? token;
        try
        {
            token = await item.SaveBookmarkAsync();
        }
        catch (Exception error)
        {
            Message = $"Could not bookmark {name}: {error.Message}";
            return;
        }
        if (token == null)
        {
            Message = "The file provider could not create a bookmark.";
            return;
        }

        var previous = _bookmarkToken;
        _bookmarkToken = token;
        BookmarkName = name;
        Message = string.Empty;
        if (previous != null && !string.Equals(previous, token, StringComparison.Ordinal))
        {
            await ReleaseBookmarkAsync(storage, previous);
        }
    }

    private async Task ShowBookmarkSizeAsync()
    {
        if (_bookmarkToken is not { } token || Storage is not { } storage)
        {
            return;
        }
        using var file = await storage.OpenFileBookmarkAsync(token);
        if (file == null)
        {
            Message = "The provider could not reopen the bookmarked file.";
            return;
        }

        var properties = await file.GetBasicPropertiesAsync();
        Message = properties.Size.HasValue
            ? $"{file.Name} · {properties.Size.Value:N0} bytes"
            : $"The provider did not report the size of {file.Name}.";
    }

    // Release the current bookmark when its Gallery closes.
    private async Task ReleaseBookmarkAsync()
    {
        if (_bookmarkToken is not { } token || Storage is not { } storage)
        {
            return;
        }
        await ReleaseBookmarkAsync(storage, token);
        _bookmarkToken = null;
        BookmarkName = null;
    }

    // Release access associated with one provider token.
    private static async Task ReleaseBookmarkAsync(IStorageProvider storage, string token)
    {
        using var file = await storage.OpenFileBookmarkAsync(token);
        if (file != null)
        {
            await file.ReleaseBookmarkAsync();
        }
    }

    // Keeps release and replacement from invalidating a bookmark during lookup.
    private async Task RunBookmarkAsync(Func<Task> operation)
    {
        if (IsBookmarkBusy || _closed)
        {
            return;
        }
        IsBookmarkBusy = true;
        try
        {
            await RunAsync(operation);
        }
        finally
        {
            if (_closed)
            {
                await RunAsync(ReleaseBookmarkAsync);
            }
            IsBookmarkBusy = false;
        }
    }

    private async Task RunAsync(Func<Task> operation)
    {
        try
        {
            await operation();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException ||
                                  OperatingSystem.IsBrowser() && e is JSException)
        {
            Message = e.Message;
        }
    }

    private static string FormatItems(IReadOnlyList<IDialogStorageItem> items) =>
        items.Count == 1 ? $"Selected: {items[0].Path}" : $"Selected {items.Count}:{Environment.NewLine}{string.Join(Environment.NewLine, items.Select(item => item.Path))}";
}
