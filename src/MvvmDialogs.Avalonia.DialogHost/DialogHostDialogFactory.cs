namespace HanumanInstitute.MvvmDialogs.Avalonia.DialogHost;

/// <summary>
/// Default framework dialog factory that will create instances of standard framework dialogs.
/// </summary>
public class DialogHostDialogFactory : DialogFactoryBase
{
    /// <summary>
    /// Initializes a new instance of a FrameworkDialog.
    /// </summary>
    /// <param name="chain">If the dialog is not handled by this class, calls this other handler next.</param>
    public DialogHostDialogFactory(IDialogFactory? chain = null)
        : base(chain)
    {
    }

    /// <inheritdoc />
    public override async Task<object?> ShowDialogAsync<TSettings>(IView? owner, TSettings settings) =>
        settings switch
        {
            DialogHostSettings s => await ShowDialogHostAsync(owner, s),
            _ => await base.ShowDialogAsync(owner, settings).ConfigureAwait(true)
        };

    private async Task<object?> ShowDialogHostAsync(IView? owner, DialogHostSettings settings)
    {
        var view = new DialogHostView(settings);
        await ShowRegisteredDialogAsync(owner, view).ConfigureAwait(true);
        return view.DialogResult;
    }
}
