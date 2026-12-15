using MvvmDialogs.Samples;

namespace AvaloniaGallery.ViewModels;

/// <summary>
/// A modal dialog that collects a text value and can refuse to close.
/// </summary>
public partial class ModalDialogViewModel(IDialogService dialogs)
    : ReactiveObject, IModalDialogViewModel, ICloseable, IViewClosing, IAppPage
{
    public string Title => "Modal dialog";

    [Reactive]
    public partial string? Text { get; set; }

    [Reactive]
    public partial bool ConfirmClose { get; set; }

    /// <summary>
    /// The child that opened this dialog, which Close owner closes.
    /// </summary>
    public ChildViewModel? Owner { get; set; }

    public bool HasOwner => Owner != null;

    public bool? DialogResult { get; private set; }

    public event EventHandler? RequestClose;

    [ReactiveCommand]
    private void Accept() => Complete(true);

    [ReactiveCommand]
    private void Cancel() => Complete(false);

    // Requests closure of the owner while this dialog is open.
    [ReactiveCommand]
    private void CloseOwner()
    {
        if (Owner is { } owner)
        {
            dialogs.Close(owner);
        }
    }

    /// <summary>
    /// Describes how the dialog ended.
    /// </summary>
    /// <param name="result">The dialog result.</param>
    /// <returns>The message to show.</returns>
    public string DescribeResult(bool? result) =>
        result == true ? (string.IsNullOrEmpty(Text) ? "Accepted." : $"Accepted: {Text}") :
        result == false ? "Cancelled." :
        "Dismissed.";

    public void OnClosing(CancelEventArgs e) => e.Cancel = ConfirmClose;

    public async Task OnClosingAsync(CancelEventArgs e)
    {
        e.Cancel = await dialogs.ShowMessageBoxAsync(this, "Close this dialog?", "Confirm close", MessageBoxButton.YesNo, defaultResult: false) != true;
        if (e.Cancel)
        {
            DialogResult = null;
        }
    }

    // Sets the result before asking the host to close.
    private void Complete(bool accepted)
    {
        DialogResult = accepted;
        RequestClose?.Invoke(this, EventArgs.Empty);
    }
}
