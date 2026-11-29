namespace WinUIGallery.ViewModels;

/// <summary>
/// Exposes the modal result and close confirmation.
/// </summary>
public partial class ModalDialogViewModel(IDialogService dialogs)
    : ObservableObject, IModalDialogViewModel, ICloseable, IViewClosing
{
    [ObservableProperty]
    public partial string Title { get; set; } = "Modal dialog";

    [ObservableProperty]
    public partial bool ConfirmClose { get; set; }

    // Gets or sets the Gallery child that opened this nested modal.
    internal ChildViewModel? Owner { get; set; }

    /// <summary>
    /// Gets whether the modal offers to close its owner.
    /// </summary>
    public bool HasOwner => Owner != null;

    public bool? DialogResult { get; private set; }

    public event EventHandler? RequestClose;

    [RelayCommand]
    private void Accept() => Complete(true);

    [RelayCommand]
    private void Cancel() => Complete(false);

    // Requests closure of the owner while this modal is open.
    [RelayCommand]
    private void CloseOwner()
    {
        if (Owner is { } owner)
        {
            dialogs.Close(owner);
        }
    }

    // Publishes the modal result before requesting close.
    private void Complete(bool accepted)
    {
        DialogResult = accepted;
        RequestClose?.Invoke(this, EventArgs.Empty);
    }

    public void OnClosing(CancelEventArgs e) => e.Cancel = ConfirmClose;

    public async Task OnClosingAsync(CancelEventArgs e)
    {
        e.Cancel = await dialogs.ShowMessageBoxAsync(this, $"Close {Title}?", "Confirm close", MessageBoxButton.YesNo, defaultResult: false) != true;
        if (e.Cancel)
        {
            DialogResult = null;
        }
    }
}
