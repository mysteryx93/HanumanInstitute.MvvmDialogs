using System.Windows.Threading;
using WpfQuickstart.ViewModels;

namespace WpfQuickstart;

/// <summary>
/// Supplies sample state to the quickstart views in the XAML designer.
/// </summary>
public static class DesignData
{
    /// <summary>
    /// Creates the sample list for the main window.
    /// </summary>
    public static MainViewModel Main { get; } = new MainViewModelDesign();

    /// <summary>
    /// Creates a name entry with example text.
    /// </summary>
    public static AddNameViewModel AddName { get; } = new()
    {
        Name = "Katherine Johnson"
    };

    // Creates a dialog service on the designer's thread.
    internal static IDialogService CreateDialogs() =>
        new DialogService(new DialogManager(dispatcher: Dispatcher.CurrentDispatcher));
}
