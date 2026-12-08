using System.Windows.Threading;
using WpfQuickstart.ViewModels;

namespace WpfQuickstart;

public static class DesignData
{
    public static MainViewModel Main { get; } = new MainViewModelDesign();

    public static AddNameViewModel AddName { get; } = new()
    {
        Name = "Katherine Johnson"
    };

    // Creates a dialog service on the designer's thread.
    internal static IDialogService CreateDialogs() =>
        new DialogService(new DialogManager(dispatcher: Dispatcher.CurrentDispatcher));
}
