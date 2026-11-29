namespace HanumanInstitute.MvvmDialogs.Wpf;

/// <summary>
/// Settings for a WPF open file dialog.
/// </summary>
public class WpfOpenFileDialogSettings : OpenFileDialogSettings
{
    /// <summary>
    /// Whether to append an extension when the user omits it. Null uses the native dialog default.
    /// </summary>
    public bool? AddExtension { get; set; }

    /// <summary>
    /// Whether the selected file must already exist. Null uses the native dialog default.
    /// </summary>
    public bool? CheckFileExists { get; set; }

    /// <summary>
    /// Whether the selected path must already exist. Null uses the native dialog default.
    /// </summary>
    public bool? CheckPathExists { get; set; }

    /// <summary>
    /// Additional locations to display in the dialog's navigation pane.
    /// </summary>
    public FileDialogCustomPlacesCollection CustomPlaces { get; } = new();
}
