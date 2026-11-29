using System.Runtime.InteropServices.JavaScript;
using Windows.Storage.Pickers;
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;
using HanumanInstitute.MvvmDialogs.WinUI.Navigation;
using Uno;

namespace HanumanInstitute.MvvmDialogs.Uno.Api;

// Opens Uno's portable pickers and retains the storage objects they return.
internal static class FrameworkDialogsApi
{
    internal static async Task<IReadOnlyList<IDialogStorageFile>> ShowOpenFileDialogAsync(NavigationRoot host, OpenFileDialogSettings settings)
    {
        settings.SelectedFileType = null;
        var picker = new FileOpenPicker();
        if (IsDocumentsFolder(settings.SuggestedStartLocation))
        {
            picker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
        }
        var filters = settings.Filters.SelectMany(filter => filter.Extensions ?? []).Select(NormalizeExtension).Distinct().ToArray();
        // Only the browser's native picker supports the wildcard alongside extension filters.
        var unrestricted = filters.Length == 0 || (filters.Contains("*") && !SupportsCombinedOpenFilters());
        foreach (var extension in unrestricted ? ["*"] : filters)
        {
            picker.FileTypeFilter.Add(extension);
        }

        if (settings.AllowMultiple == true)
        {
            return (await picker.PickMultipleFilesAsync()).Select(file => (IDialogStorageFile)new UnoDialogStorageFile(file)).ToArray();
        }

        var file = await picker.PickSingleFileAsync();
        return file == null ? [] : [new UnoDialogStorageFile
    (
    file
    )
    ]
    ;
    }
    internal
    static
    async
    Task
    <
    IDialogStorageFile
    ?
    >
    ShowSaveFileDialogAsync
    (
    NavigationRoot
    host
    ,
    SaveFileDialogSettings
    settings
    )
    {
    settings
    .
    SelectedFileType
    =
    null
    ;
    var
    picker
    =
    new
    FileSavePicker
    {
    SuggestedFileName
    =
    settings
    .
    SuggestedFileName
    ??
    string
    .
    Empty
    }
    ;
    if
    (
    IsDocumentsFolder
    (
    settings
    .
    SuggestedStartLocation
    )
    )
    {
    picker
    .
    SuggestedStartLocation
    =
    PickerLocationId
    .
    DocumentsLibrary
    ;
    }
    var
    extension
    =
    settings
    .
    DefaultExtension
    ;
    foreach
    (
    var
    filter
    in
    settings
    .
    Filters
    )
    {
    var
    extensions
    =
    (
    filter
    .
    Extensions
    ??
    [
    ]
    )
    .
    Select
    (
    NormalizeExtension
    )
    .
    Where
    (
    value
    =>
    value
    !=
    "*"
    )
    .
    Distinct
    (
    )
    .
    ToList
    (
    )
    ;
    if
    (
    extensions
    .
    Count
    !=
    0
    )
    {
    filter
    .
    AddPickerChoice
    (
    picker
    .
    FileTypeChoices
    ,
    extensions
    )
    ;
    }
    }
    if
    (
    picker
    .
    FileTypeChoices
    .
    Count
    ==
    0
    )
    {
    picker
    .
    FileTypeChoices
    [
    "All files"
    ]
    =
    [
    string
    .
    IsNullOrEmpty
    (
    extension) ? "." : NormalizeExtension(extension)];
        }
        if (!string.IsNullOrEmpty(extension))
        {
            picker.DefaultFileExtension = NormalizeExtension
    (
    extension
    )
    ;
    }
    var
    file
    =
    await
    picker
    .
    PickSaveFileAsync
    (
    )
    ;
    return
    file
    ==
    null
    ?
    null
    :
    new
    UnoDialogStorageFile
    (
    file
    )
    ;
    }
    internal
    static
    async
    Task
    <
    IReadOnlyList
    <
    IDialogStorageFolder>> ShowOpenFolderDialogAsync(NavigationRoot host, OpenFolderDialogSettings settings)
    {
        var picker = new FolderPicker();
        if (IsDocumentsFolder(settings.SuggestedStartLocation))
        {
            picker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
        }
        picker.FileTypeFilter.Add("*");
        var folder = await picker.PickSingleFolderAsync();
        return folder == null ? [] : [new UnoDialogStorageFolder(folder)];
    }

    // Match Uno's browser picker selection so the upload fallback receives only "*" for an unrestricted open.
    private static bool SupportsCombinedOpenFilters() =>
        OperatingSystem.IsBrowser() &&
        WinRTFeatureConfiguration.Storage.Pickers.WasmConfiguration.HasFlag(WasmPickerConfiguration.FileSystemAccessApi) &&
        JSHost.GlobalThis.GetTypeOfProperty("showOpenFilePicker") == "function";

    // Uno's portable picker accepts known locations rather than arbitrary folder paths.
    private static bool IsDocumentsFolder(IDialogStorageFolder? folder)
    {
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        return !string.IsNullOrEmpty(documents) &&
            string.Equals(folder?.LocalPath?.TrimEnd(System.IO.Path.DirectorySeparatorChar),
                documents.TrimEnd(System.IO.Path.DirectorySeparatorChar),
                OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    }

    // Uses the extension format expected by Windows.Storage pickers.
    private static string NormalizeExtension(string extension) => extension == "*" ? "*" : "." + extension.TrimStart('.').ToLowerInvariant();
}
