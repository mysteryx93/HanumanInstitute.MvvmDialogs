using OokiiFolderPicker.ViewModels;

namespace OokiiFolderPicker;

/// <summary>
/// Supplies sample data for the XAML previewer.
/// </summary>
public static class DesignData
{
    /// <summary>
    /// Gets a sample folder selection.
    /// </summary>
    public static MainViewModel Main => new(new DialogService(new DialogManager()))
    {
        Result = "C:\\Example"
    };
}
