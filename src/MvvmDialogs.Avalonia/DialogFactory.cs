using HanumanInstitute.MvvmDialogs.FrameworkDialogs;

namespace HanumanInstitute.MvvmDialogs.Avalonia;

/// <summary>
/// Handles OpenFileDialog, SaveFileDialog and OpenFolderDialog for Avalonia.
/// </summary>
public partial class DialogFactory : DialogFactoryBase
{
    /// <summary>
    /// Initializes a new instance of a FrameworkDialog.
    /// </summary>
    /// <param name="chain">If the dialog is not handled by this class, calls this other handler next.</param>
    public DialogFactory(IDialogFactory? chain = null)
        : base(chain)
    {
    }

    /// <inheritdoc />
    public override async Task<object?> ShowDialogAsync<TSettings>(IView? owner, TSettings settings) =>
        settings switch
        {
            OpenFolderDialogSettings s => await ShowOpenFolderDialogAsync(owner, s).ConfigureAwait(true),
            OpenFileDialogSettings s => await ShowOpenFileDialogAsync(owner, s).ConfigureAwait(true),
            SaveFileDialogSettings s => await ShowSaveFileDialogAsync(owner, s).ConfigureAwait(true),
            _ => await base.ShowDialogAsync(owner, settings).ConfigureAwait(true)
        };

    private async Task<IReadOnlyList<IDialogStorageFolder>> ShowOpenFolderDialogAsync(IView? owner, OpenFolderDialogSettings settings)
    {
        var apiSettings = new FolderPickerOpenOptions
        {
            AllowMultiple = settings.AllowMultiple ?? false
        };
        var storage = GetStorage(owner);
        using var acquiredStartFolder = await ApplySharedSettingsAsync(storage, apiSettings, settings);

        return (await storage.OpenFolderPickerAsync(apiSettings)).Select(folder => folder.ToDialog()).ToList();
    }

    private async Task<IReadOnlyList<IDialogStorageFile>> ShowOpenFileDialogAsync(IView? owner, OpenFileDialogSettings settings)
    {
        var filters = settings.Filters.ToArray();
        var choices = SyncFilters(filters);
        var apiSettings = new FilePickerOpenOptions
        {
            AllowMultiple = settings.AllowMultiple ?? false,
            SuggestedFileName = settings.SuggestedFileName,
            FileTypeFilter = choices,
            SuggestedFileType = FindMappedFilter(filters, choices, settings.SuggestedFileType)
        };
        var storage = GetStorage(owner);
        using var acquiredStartFolder = await ApplySharedSettingsAsync(storage, apiSettings, settings);

        var result = await storage.OpenFilePickerWithResultAsync(apiSettings).ConfigureAwait(true);
        var files = (result.Files ?? []).Select(file => file.ToDialog()).ToList();
        settings.SelectedFileType = files.Count == 0 ? null : FilterFor(filters, choices, result.SelectedFileType);
        return files;
    }

    private async Task<IDialogStorageFile?> ShowSaveFileDialogAsync(IView? owner, SaveFileDialogSettings settings)
    {
        var filters = settings.Filters.ToArray();
        var choices = SyncFilters(filters);
        var apiSettings = new FilePickerSaveOptions
        {
            DefaultExtension = string.IsNullOrEmpty(settings.DefaultExtension) ? null : settings.DefaultExtension,
            FileTypeChoices = choices,
            SuggestedFileName = settings.SuggestedFileName,
            SuggestedFileType = FindMappedFilter(filters, choices, settings.SuggestedFileType)
        };
        if (settings.ShowOverwritePrompt.HasValue)
        {
            apiSettings.ShowOverwritePrompt = settings.ShowOverwritePrompt.Value;
        }

        var storage = GetStorage(owner);
        using var acquiredStartFolder = await ApplySharedSettingsAsync(storage, apiSettings, settings);

        var result = await storage.SaveFilePickerWithResultAsync(apiSettings).ConfigureAwait(true);
        settings.SelectedFileType = result.File == null ? null : FilterFor(filters, choices, result.SelectedFileType);
        return result.File?.ToDialog();
    }

    // Resolves the provider from the top level that owns the dialog.
    private static IStorageProvider GetStorage(IView? owner)
    {
        var control = owner.GetOverlayOwner().CheckNotNull();
        return TopLevel.GetTopLevel(control)?.StorageProvider ??
               throw new ArgumentException("The dialog owner is not attached to a top-level view, so it has no storage provider.", nameof(owner));
    }

    // Sets the picker options and returns only a start folder acquired by this factory.
    private static async Task<IStorageFolder?> ApplySharedSettingsAsync(IStorageProvider storage, PickerOptions options, PickerDialogSettings settings)
    {
        options.Title = settings.Title;
        if (settings.SuggestedStartLocation is not { } start)
        {
            return null;
        }

        if (start is AvaloniaDialogStorageFolder borrowed)
        {
            options.SuggestedStartLocation = borrowed.Source;
            return null;
        }

        var folder = start.LocalPath is { } path
            ? await storage.TryGetFolderFromPathAsync(path).ConfigureAwait(true)
            : await storage.TryGetFolderFromPathAsync(start.Path).ConfigureAwait(true);
        options.SuggestedStartLocation = folder;
        return folder;
    }

    // The picker returns the file type instance this factory created.
    private static FileFilter? FilterFor(IList<FileFilter> filters, IList<FilePickerFileType> mapped, FilePickerFileType? selected)
    {
        if (selected == null)
        {
            return null;
        }

        FileFilter? match = null;
        for (var i = 0; i < mapped.Count && i < filters.Count; i++)
        {
            if (ReferenceEquals(mapped[i], selected))
            {
                // More than one filter can map to Avalonia's all-files instance.
                if (match != null)
                {
                    return null;
                }
                match = filters[i];
            }
        }
        return match;
    }

    private static FilePickerFileType? FindMappedFilter(IList<FileFilter> filters, IList<FilePickerFileType> mapped, FileFilter? selected)
    {
        if (selected == null)
        {
            return null;
        }

        var index = selected.IndexIn(filters);
        return index < 0 ? null : mapped[index];
    }

    // Supplies the normalized extensions and platform metadata expected by the storage provider.
    private List<FilePickerFileType> SyncFilters(IList<FileFilter> filters) =>
        filters.Select(ToPickerType).ToList();

    // Uses the provider's all-files type so browser pickers can identify the unrestricted choice.
    private FilePickerFileType ToPickerType(FileFilter filter)
    {
        var extensions = filter.Extensions?.Select(extension => extension.TrimStart('.')).ToArray() ?? [];
        if (extensions.Contains("*"))
        {
            return FilePickerFileTypes.All;
        }

        var types = extensions.Select(GetFileType).ToArray();
        var appleTypes = types.Select(type => type.AppleType).OfType<string>().Distinct().ToArray();
        // Avalonia iOS resolves patterns first. Supply identifiers directly when all extensions are mapped.
        var useAppleTypes = OperatingSystem.IsIOS() && types.Length > 0 && types.All(type => type.AppleType != null);
        return new FilePickerFileType(filter.NameToString(filter.ExtensionsToString()))
        {
            Patterns = useAppleTypes ? null : extensions.Select(extension => "*." + extension).ToArray(),
            MimeTypes = types.Select(type => type.MimeType).OfType<string>().Distinct().ToArray(),
            AppleUniformTypeIdentifiers = appleTypes
        };
    }
}
