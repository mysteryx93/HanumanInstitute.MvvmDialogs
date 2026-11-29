namespace HanumanInstitute.MvvmDialogs.FrameworkDialogs;

/// <summary>
/// Settings for FolderBrowserDialog.
/// </summary>
public class OpenFolderDialogSettings : PickerDialogSettings
{
    /// <summary>
    /// Gets or sets whether multiple folders can be selected.
    /// True requests multiple selection where supported, false requests a single folder,
    /// and null leaves the choice to the dialog adapter.
    /// </summary>
    public bool? AllowMultiple { get; set; }

    /// <summary>
    /// Callback to invoke when the user clicks the help button. Setting this will display a help button.
    /// </summary>
    public EventHandler? HelpRequest { get; set; }
}
