using HanumanInstitute.MvvmDialogs.FrameworkDialogs;
using HanumanInstitute.MvvmDialogs.WinUI.Api;

namespace HanumanInstitute.MvvmDialogs.WinUI;

/// <summary>
/// Routes framework dialog settings to the WinUI dialog API or the next factory.
/// </summary>
public partial class DialogFactory : DialogFactoryBase
{
    /// <summary>
    /// Creates a factory with an optional fallback for custom dialog settings.
    /// </summary>
    /// <param name="chain">The next factory in the chain.</param>
    public DialogFactory(IDialogFactory? chain = null) : base(chain)
    {
    }

    /// <summary>
    /// Gets the dialog manager that uses this factory chain.
    /// </summary>
    /// <exception cref="InvalidOperationException">No WinUI dialog manager uses the chain.</exception>
    protected DialogManager Manager =>
        GetDialogManager() as DialogManager ?? throw new InvalidOperationException("A WinUI dialog manager is required.");

    /// <summary>
    /// Right-aligns message-box text and uses right-to-left reading order.
    /// </summary>
    public bool MessageBoxRightToLeft { get; set; }

    /// <inheritdoc />
    /// <exception cref="NotSupportedException">No factory handles the settings type.</exception>
    public override async Task<object?> ShowDialogAsync<TSettings>(IView? owner, TSettings settings) =>
        settings switch
        {
            MessageBoxSettings message => await ShowMessageBoxAsync(owner, message),
            OpenFileDialogSettings open => await FrameworkDialogsApi.ShowOpenFileDialogAsync(Manager.FindNavigation(owner), open),
            SaveFileDialogSettings save => await FrameworkDialogsApi.ShowSaveFileDialogAsync(Manager.FindNavigation(owner), save),
            OpenFolderDialogSettings folder => await FrameworkDialogsApi.ShowOpenFolderDialogAsync(Manager.FindNavigation(owner), folder),
            _ => await base.ShowDialogAsync(owner, settings)
        };

    // Presents the message in the owner's window, owned by the main window's current page when there is no explicit owner.
    private Task<bool?> ShowMessageBoxAsync(IView? owner, MessageBoxSettings settings)
    {
        var navigation = Manager.FindNavigation(owner);
        return navigation.Popups.ShowMessageBoxAsync(
            owner ?? navigation.Stack.Current ?? throw new InvalidOperationException("The main window has no page."), settings, MessageBoxRightToLeft);
    }
}
