using Win32Button = System.Windows.MessageBoxButton;
using Win32Image = System.Windows.MessageBoxImage;
using Win32Result = System.Windows.MessageBoxResult;
using Win32Options = System.Windows.MessageBoxOptions;
using MessageBoxButton = HanumanInstitute.MvvmDialogs.FrameworkDialogs.MessageBoxButton;
using MessageBoxImage = HanumanInstitute.MvvmDialogs.FrameworkDialogs.MessageBoxImage;

namespace HanumanInstitute.MvvmDialogs.Wpf;

/// <summary>
/// Handles OpenFileDialog, SaveFileDialog and OpenFolderDialog for WPF.
/// </summary>
public class DialogFactory : DialogFactorySyncBase
{
    /// <summary>
    /// Initializes a new instance of a FrameworkDialog.
    /// </summary>
    /// <param name="chain">If the dialog is not handled by this class, calls this other handler next.</param>
    public DialogFactory(IDialogFactory? chain = null)
        : base(chain)
    {
    }

    /// <summary>
    /// Gets or sets whether message boxes are displayed right-to-left (RightAlign+RtlReading).
    /// </summary>
    public bool MessageBoxRightToLeft { get; set; }

    /// <summary>
    /// Gets or sets whether to display on the default desktop of the interactive window station. Specifies that the message box is displayed from a .NET Windows Service application in order to notify the user of an event.
    /// </summary>
    public bool MessageBoxDefaultDesktopOnly { get; set; }

    /// <summary>
    /// Gets or sets whether to display on the currently active desktop even if a user is not logged on to the computer. Specifies that the message box is displayed from a .NET Windows Service application in order to notify the user of an event.
    /// </summary>
    public bool MessageBoxServiceNotification { get; set; }

    // Gets whether message boxes requested without an owner are desktop notifications.
    internal bool UsesDesktopNotifications => MessageBoxDefaultDesktopOnly || MessageBoxServiceNotification;

    /// <inheritdoc />
    public override async Task<object?> ShowDialogAsync<TSettings>(IView? owner, TSettings settings)
    {
        if (GetDialog(settings) is not { } show)
        {
            return await base.ShowDialogAsync(owner, settings).ConfigureAwait(true);
        }

        var window = GetOwner(owner);
        // Normal priority can start the next box inside the first box's modal loop before Windows shows it.
        var priority = settings is MessageBoxSettings ? DispatcherPriority.Background : DispatcherPriority.Normal;
        return await Application.Current.Dispatcher.InvokeAsync(() => show(window), priority);
    }

    /// <inheritdoc />
    public override object? ShowDialog<TSettings>(IView? owner, TSettings settings) =>
        GetDialog(settings) is { } show ? show(GetOwner(owner)) : base.ShowDialog(owner, settings);

    // Resolve the native owner only for settings handled by this factory.
    private static Window? GetOwner(IView? owner) =>
        owner == null ? null : owner.RefObj as Window ??
            throw new ArgumentException("The owner must reference a WPF window.", nameof(owner));

    private Func<Window?, object?>? GetDialog<TSettings>(TSettings settings) =>
        settings switch
        {
            OpenFolderDialogSettings s => window => ShowOpenFolderDialog(window, s),
            OpenFileDialogSettings s => window => ShowOpenFileDialog(window, s),
            SaveFileDialogSettings s => window => ShowSaveFileDialog(window, s),
            MessageBoxSettings s => window => ShowMessageBox(window, s),
            _ => null
        };

    // Configures and shows the native folder picker for this target.
    private static IReadOnlyList<IDialogStorageFolder> ShowOpenFolderDialog(Window? owner, OpenFolderDialogSettings settings)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = settings.Title
        };
#if NET10_0_OR_GREATER
        dialog.InitialDirectory = settings.SuggestedStartLocation?.LocalPath ?? string.Empty;
        dialog.Multiselect = settings.AllowMultiple ?? false;
#else
        dialog.SelectedPath = settings.SuggestedStartLocation?.LocalPath;
#endif
        if (settings.HelpRequest != null)
        {
            dialog.HelpRequest += settings.HelpRequest;
        }
        if (dialog.ShowDialog(owner) != DialogResult.OK)
        {
            return [];
        }

#if NET10_0_OR_GREATER
        return dialog.SelectedPaths.Select(x => new DesktopDialogStorageFolder(x)).ToArray();
#else
        return [new DesktopDialogStorageFolder(dialog.SelectedPath!)];
#endif
    }

    // Reads the selected filter and checkbox state from the accepted native dialog.
    private static IReadOnlyList<IDialogStorageFile> ShowOpenFileDialog(Window? owner, OpenFileDialogSettings settings)
    {
        using var dialog = new OpenFileDialog
        {
            Multiselect = settings.AllowMultiple ?? false,
            ReadOnlyChecked = settings.ReadOnlyChecked,
            ShowReadOnly = settings.ShowReadOnly
        };
        if (settings is WpfOpenFileDialogSettings wpfSettings)
        {
            ApplyWpfFileSettings(
                dialog,
                wpfSettings.AddExtension,
                wpfSettings.CheckFileExists,
                wpfSettings.CheckPathExists,
                wpfSettings.CustomPlaces);
        }
        var filters = ApplyFileSettings(dialog, settings);

        settings.SelectedFileType = null;
        if (dialog.ShowDialog(owner) != DialogResult.OK)
        {
            return [];
        }

        settings.ReadOnlyChecked = dialog.ReadOnlyChecked;
        settings.SelectedFileType = FilterAt(filters, dialog.FilterIndex);
        return dialog.FileNames.Select(x => new DesktopDialogStorageFile(x)).ToArray();
    }

    // Applies optional save settings and returns the accepted native path.
    private static IDialogStorageFile? ShowSaveFileDialog(Window? owner, SaveFileDialogSettings settings)
    {
        using var dialog = new SaveFileDialog
        {
            DefaultExt = settings.DefaultExtension ?? string.Empty
        };
        if (settings is WpfSaveFileDialogSettings wpfSettings)
        {
            ApplyWpfFileSettings(
                dialog,
                wpfSettings.AddExtension,
                wpfSettings.CheckFileExists,
                wpfSettings.CheckPathExists,
                wpfSettings.CustomPlaces);
            if (wpfSettings.CreatePrompt.HasValue)
            {
                dialog.CreatePrompt = wpfSettings.CreatePrompt.Value;
            }
        }
        if (settings.ShowOverwritePrompt.HasValue)
        {
            dialog.OverwritePrompt = settings.ShowOverwritePrompt.Value;
        }
        var filters = ApplyFileSettings(dialog, settings);

        settings.SelectedFileType = null;
        if (dialog.ShowDialog(owner) != DialogResult.OK)
        {
            return null;
        }

        settings.SelectedFileType = FilterAt(filters, dialog.FilterIndex);
        return new DesktopDialogStorageFile(dialog.FileName);
    }

    // Applies explicit WPF overrides and leaves unspecified properties at native defaults.
    private static void ApplyWpfFileSettings(
        FileDialog dialog, bool? addExtension, bool? checkFileExists,
        bool? checkPathExists, FileDialogCustomPlacesCollection customPlaces)
    {
        if (addExtension.HasValue)
        {
            dialog.AddExtension = addExtension.Value;
        }
        if (checkFileExists.HasValue)
        {
            dialog.CheckFileExists = checkFileExists.Value;
        }
        if (checkPathExists.HasValue)
        {
            dialog.CheckPathExists = checkPathExists.Value;
        }
        foreach (var place in customPlaces)
        {
            dialog.CustomPlaces.Add(place);
        }
    }

    // Maps shared settings and returns the filter order used by the native dialog.
    private static FileFilter[] ApplyFileSettings(FileDialog dialog, FileDialogSettings settings)
    {
        dialog.InitialDirectory = settings.SuggestedStartLocation?.LocalPath ?? string.Empty;
        dialog.FileName = settings.SuggestedFileName;
        dialog.DereferenceLinks = settings.DereferenceLinks;
        var filters = settings.Filters.ToArray();
        dialog.Filter = SyncFilters(filters);
        var index = settings.SuggestedFileType?.IndexIn(filters) ?? -1;
        if (index >= 0)
        {
            dialog.FilterIndex = index + 1;
        }
        dialog.Title = settings.Title;
        dialog.ShowHelp = settings.HelpRequest != null;
        if (settings.HelpRequest != null)
        {
            dialog.HelpRequest += settings.HelpRequest;
        }
        return filters;
    }

    // Encodes the list of filters in the Win32 API format:
    // "Image Files (*.BMP;*.JPG;*.GIF)|*.BMP;*.JPG;*.GIF|All files (*.*)|*.*"
    // The list of filters to encode.
    // A string representation of the list compatible with Win32 API.
    private static string SyncFilters(IList<FileFilter> filters)
    {
        return string.Join(
            "|",
            filters.Select(filter =>
            {
                var pattern = filter.ExtensionsToString();
                return $"{filter.NameToString(pattern)}|{pattern}";
            }));
    }

    private static FileFilter? FilterAt(IList<FileFilter> filters, int filterIndex)
    {
        var index = filterIndex - 1;
        if (index < 0 || index >= filters.Count)
        {
            return null;
        }

        return filters[index];
    }

    // Shows the message box with the native owner overload when one is available.
    private bool? ShowMessageBox(Window? owner, MessageBoxSettings settings)
    {
        var buttons = SyncButton(settings.Button);
        var icon = SyncIcon(settings.Icon);
        var defaultButton = SyncDefault(settings.Button, settings.DefaultValue);
        var options = SyncOptions(includeDesktopNotifications: owner == null);
        var button = owner != null
            ? MessageBox.Show(owner, settings.Content, settings.Title, buttons, icon, defaultButton, options)
            : MessageBox.Show(settings.Content, settings.Title, buttons, icon, defaultButton, options);
        return button switch
        {
            Win32Result.Yes => true,
            Win32Result.OK => true,
            Win32Result.No => false,
            Win32Result.Cancel => null,
            _ => null
        };
    }

    private static Win32Button SyncButton(MessageBoxButton value) =>
        (value) switch
        {
            MessageBoxButton.Ok => Win32Button.OK,
            MessageBoxButton.YesNo => Win32Button.YesNo,
            MessageBoxButton.OkCancel => Win32Button.OKCancel,
            MessageBoxButton.YesNoCancel => Win32Button.YesNoCancel,
            _ => Win32Button.OK
        };

    private static Win32Image SyncIcon(MessageBoxImage value) =>
        (value) switch
        {
            MessageBoxImage.None => Win32Image.None,
            MessageBoxImage.Error => Win32Image.Error,
            MessageBoxImage.Exclamation => Win32Image.Exclamation,
            MessageBoxImage.Information => Win32Image.Information,
            MessageBoxImage.Stop => Win32Image.Stop,
            MessageBoxImage.Warning => Win32Image.Warning,
            _ => Win32Image.None
        };

    private static Win32Result SyncDefault(MessageBoxButton buttons, bool? value) =>
        buttons switch
        {
            MessageBoxButton.Ok => Win32Result.OK,
            MessageBoxButton.YesNo => value == true ? Win32Result.Yes : Win32Result.No,
            MessageBoxButton.OkCancel => value == true ? Win32Result.OK : Win32Result.Cancel,
            MessageBoxButton.YesNoCancel => value switch
            {
                true => Win32Result.Yes,
                false => Win32Result.No,
                _ => Win32Result.Cancel
            },
            _ => Win32Result.None
        };

    // WPF accepts the desktop notification flags only on the ownerless overload.
    private Win32Options SyncOptions(bool includeDesktopNotifications) =>
        EvalOption(includeDesktopNotifications && MessageBoxDefaultDesktopOnly, Win32Options.DefaultDesktopOnly) |
        EvalOption(MessageBoxRightToLeft, Win32Options.RightAlign) |
        EvalOption(MessageBoxRightToLeft, Win32Options.RtlReading) |
        EvalOption(includeDesktopNotifications && MessageBoxServiceNotification, Win32Options.ServiceNotification);

    private static Win32Options EvalOption(bool cond, Win32Options option) =>
        cond ? option : Win32Options.None;
}
