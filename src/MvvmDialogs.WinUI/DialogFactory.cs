using HanumanInstitute.MvvmDialogs.FrameworkDialogs;

#if MVVMDIALOGS_UNO
using HanumanInstitute.MvvmDialogs.Uno.Api;

namespace HanumanInstitute.MvvmDialogs.Uno;
#else
using HanumanInstitute.MvvmDialogs.WinUI.Api;

namespace HanumanInstitute.MvvmDialogs.WinUI;
#endif

/// <summary>
/// Routes framework dialog settings to the WinUI dialog API or the next factory.
/// </summary>
public partial class DialogFactory : IDialogFactory
{
    /// <summary>
    /// Creates a factory with an optional fallback for custom dialog settings.
    /// </summary>
    /// <param name="chain">The next factory in the chain.</param>
    public DialogFactory(IDialogFactory? chain = null)
    {
        Chain = chain;
        ChainTop = this;
        for (var item = chain; item is DialogFactory factory; item = factory.Chain)
        {
            factory.ChainTop = this;
        }
    }

    private DialogManager Manager =>
        DialogManager as DialogManager ?? ChainTop.DialogManager as DialogManager ??
        throw new InvalidOperationException("A compatible dialog manager is required.");

    /// <summary>
    /// Right-aligns message-box text and uses right-to-left reading order.
    /// </summary>
    public bool MessageBoxRightToLeft { get; set; }

    /// <inheritdoc />
    public IDialogManager? DialogManager { get; set; }

    /// <inheritdoc />
    public IDialogFactory? Chain { get; }

    /// <inheritdoc />
    public IDialogFactory ChainTop { get; private set; }

    /// <inheritdoc />
    /// <exception cref="NotSupportedException">No factory handles the settings type.</exception>
    public virtual async Task<object?> ShowDialogAsync<TSettings>(IView? owner, TSettings settings) =>
        settings switch
        {
            MessageBoxSettings message => await ShowMessageBoxAsync(owner, message),
            OpenFileDialogSettings open => await FrameworkDialogsApi.ShowOpenFileDialogAsync(Manager.GetRoot(owner), open),
            SaveFileDialogSettings save => await FrameworkDialogsApi.ShowSaveFileDialogAsync(Manager.GetRoot(owner), save),
            OpenFolderDialogSettings folder => await FrameworkDialogsApi.ShowOpenFolderDialogAsync(Manager.GetRoot(owner), folder),
            _ when Chain != null => await Chain.ShowDialogAsync(owner, settings),
            _ => throw new NotSupportedException($"There is no registered dialog for settings of type {typeof(TSettings).Name}.")
        };

    // Presents the message in the resolved host, using its root view when there is no explicit owner.
    private Task<bool?> ShowMessageBoxAsync(IView? owner, MessageBoxSettings settings)
    {
        var host = Manager.GetRoot(owner);
        return host.Popups.ShowMessageBoxAsync(owner ?? host.RootView, settings, MessageBoxRightToLeft);
    }
}
