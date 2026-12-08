// ReSharper disable MemberCanBePrivate.Global

namespace HanumanInstitute.MvvmDialogs.Avalonia;

/// <summary>
/// Interface representing a framework dialog.
/// </summary>
public abstract class DialogFactoryBase : IDialogFactory
{
    /// <inheritdoc />
    public IDialogManager? DialogManager { get; set; }

    /// <inheritdoc />
    public IDialogFactory? Chain { get; }

    /// <inheritdoc />
    public IDialogFactory ChainTop { get; private set; }

    /// <summary>
    /// Initializes a new instance of a FrameworkDialog.
    /// </summary>
    /// <param name="chain">If the dialog is not handled by this class, calls this other handler next.</param>
    protected DialogFactoryBase(IDialogFactory? chain)
    {
        Chain = chain;
        ChainTop = this;

        // Set ChainTop recursively.
        var item = chain;
        while (item is DialogFactoryBase f)
        {
            f.ChainTop = this;
            item = f.Chain;
        }
    }

    /// <inheritdoc />
    public virtual async Task<object?> ShowDialogAsync<TSettings>(IView? owner, TSettings settings)
    {
        return Chain != null
            ? await Chain.ShowDialogAsync(owner, settings).ConfigureAwait(true)
            : throw new NotSupportedException($"There is no registered dialog in IDialogFactory for settings of type {typeof(TSettings).Name}.");
    }

    /// <summary>
    /// Shows a dialog and registers its view model for the lifetime of the show operation.
    /// </summary>
    /// <param name="owner">The owner of the dialog.</param>
    /// <param name="view">The dialog view to show.</param>
    protected async Task ShowRegisteredDialogAsync(IView? owner, IView view)
    {
        owner.CheckNotNull();
        using var registration = view.ViewModel is { } model ? GetDialogManager().RegisterView(model, view, owner) : null;
        await view.ShowDialogAsync(owner).ConfigureAwait(true);
    }

    /// <summary>
    /// Returns the <see cref="IDialogManager"/> set on the root factory.
    /// </summary>
    /// <returns>The <see cref="IDialogManager"/>.</returns>
    public IDialogManager GetDialogManager() =>
        ChainTop.DialogManager ?? throw new NullReferenceException("Missing IDialogManager reference in root DialogFactory.");
}
