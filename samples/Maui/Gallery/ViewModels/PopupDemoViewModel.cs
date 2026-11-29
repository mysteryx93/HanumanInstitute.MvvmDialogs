namespace MauiGallery.ViewModels;

/// <summary>
/// Returns the result of the gallery popup.
/// </summary>
public partial class PopupDemoViewModel : ReactiveObject, IModalDialogViewModel, ICloseable
{
    public bool? DialogResult { get; private set; }

    public event EventHandler? RequestClose;

    [ReactiveCommand]
    private void Accept() => Complete(true);

    [ReactiveCommand]
    private void Cancel() => Complete(false);

    // Publishes the result before asking the dialog service to close the popup.
    private void Complete(bool result)
    {
        DialogResult = result;
        RequestClose?.Invoke(this, EventArgs.Empty);
    }
}
