namespace HanumanInstitute.MvvmDialogs.Wpf;

/// <summary>
/// Base of a WPF dialog factory in a chain, which shows dialogs synchronously or asynchronously.
/// Each factory in the chain must support synchronous calls.
/// </summary>
public abstract class DialogFactoryBaseSync : DialogFactoryBase, IDialogFactorySync
{
    /// <summary>
    /// Initializes a factory that passes unhandled settings to the next one.
    /// </summary>
    /// <param name="chain">The next factory in the chain, or null for the last one.</param>
    protected DialogFactoryBaseSync(IDialogFactory? chain) : base(chain)
    {
    }

    /// <inheritdoc />
    /// <remarks>Override this method for synchronous dialogs and pass unhandled settings to the next factory.</remarks>
    public virtual object? ShowDialog<TSettings>(IView? owner, TSettings settings) =>
        Chain != null
            ? Chain.AsSync().ShowDialog(owner, settings)
            : throw new NotSupportedException($"There is no registered dialog for settings of type {typeof(TSettings).Name}.");
}
