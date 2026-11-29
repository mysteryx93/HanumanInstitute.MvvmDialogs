namespace HanumanInstitute.MvvmDialogs.FrameworkDialogs;

/// <summary>
/// Settings for OpenFileDialog.
/// </summary>
public class OpenFileDialogSettings : FileDialogSettings
{
    /// <summary>
    /// DO NOT USE. Use OpenFileDialog / OpenFilesDialog instead.
    /// </summary>
    public bool? AllowMultiple { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the open file dialog contains a read-only check box.
    /// Supported by the WPF file picker.
    /// </summary>
    public bool ShowReadOnly { get; set; }

    /// <summary>
    /// Gets or sets the state of the read-only check box before showing the WPF file picker.
    /// The WPF picker updates this value when the user accepts the selection.
    /// </summary>
    public bool ReadOnlyChecked { get; set; }
}
