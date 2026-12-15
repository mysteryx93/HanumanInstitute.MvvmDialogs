namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Base of a dialog factory in a chain. A factory shows the dialogs whose settings it handles and passes the others to the next one.
/// </summary>
public abstract class DialogFactoryBase : IDialogFactory
{
    /// <summary>
    /// Initializes a factory that passes unhandled settings to the next one.
    /// </summary>
    /// <param name="chain">The next factory in the chain, or null for the last one.</param>
    protected DialogFactoryBase(IDialogFactory? chain)
    {
        Chain = chain;
        ChainTop = this;
        // Each factory deriving from this class below this one learns the top of the chain, which receives the dialog manager.
        for (var item = chain; item is DialogFactoryBase factory; item = factory.Chain)
        {
            factory.ChainTop = this;
        }
    }

    /// <inheritdoc />
    public IDialogManager? DialogManager { get; set; }

    /// <inheritdoc />
    public IDialogFactory? Chain { get; }

    /// <inheritdoc />
    public IDialogFactory ChainTop { get; private set; }

    /// <inheritdoc />
    /// <remarks>Passes the settings to the next factory. Override it to handle settings, and call it for the others.</remarks>
    /// <exception cref="NotSupportedException">No factory in the chain handles the settings.</exception>
    public virtual async Task<object?> ShowDialogAsync<TSettings>(IView? owner, TSettings settings) =>
        Chain != null
            ? await Chain.ShowDialogAsync(owner, settings).ConfigureAwait(true)
            : throw new NotSupportedException($"There is no registered dialog for settings of type {typeof(TSettings).Name}.");

    /// <summary>
    /// Returns the dialog manager that the top of the chain received.
    /// </summary>
    /// <returns>The dialog manager.</returns>
    /// <exception cref="InvalidOperationException">No dialog manager uses the chain.</exception>
    public IDialogManager GetDialogManager() =>
        ChainTop.DialogManager ??
        throw new InvalidOperationException("No dialog manager uses this dialog factory. Pass the first factory of the chain to the dialog manager.");

    /// <summary>
    /// Shows a dialog and registers its view model for the lifetime of the show operation.
    /// </summary>
    /// <param name="owner">The owner of the dialog.</param>
    /// <param name="view">The dialog view to show.</param>
    /// <exception cref="ArgumentNullException">The owner is null.</exception>
    protected async Task ShowRegisteredDialogAsync(IView? owner, IView view)
    {
        var host = owner.CheckNotNull();
        using var registration = view.ViewModel is { } model ? GetDialogManager().RegisterView(model, view, host) : null;
        await view.ShowDialogAsync(host).ConfigureAwait(true);
    }
}
