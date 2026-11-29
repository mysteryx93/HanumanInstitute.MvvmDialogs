namespace AvaloniaGallery.ViewModels;

/// <summary>
/// Collects text and reports the result of the modal interaction.
/// </summary>
public partial class EntryViewModel : ReactiveObject, IModalDialogViewModel, ICloseable, IViewClosing
{
    private readonly IDialogService _dialogs;

    public EntryViewModel(IDialogService dialogs)
    {
        _dialogs = dialogs;
        Accept = ReactiveCommand.Create(() => Complete(true));
        Cancel = ReactiveCommand.Create(() => Complete(false));
    }

    [Reactive]
    public partial string? Text { get; set; }

    public bool? DialogResult { get; private set; }

    public event EventHandler? RequestClose;

    public RxCommandVoid Accept { get; }
    public RxCommandVoid Cancel { get; }

    [Reactive]
    public partial bool ConfirmClose { get; set; }

    public bool HasChildPage => ChildPage != null;

    // The page that opened this dialog.
    internal ChildViewModel? ChildPage
    {
        get => field;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(HasChildPage));
        }
    }

    // Request closure of the owner through the navigation stack.
    [ReactiveCommand]
    private void CloseChildPage()
    {
        if (ChildPage is { } owner)
        {
            _dialogs.Close(owner);
        }
    }

    public void OnClosing(CancelEventArgs e) => e.Cancel = ConfirmClose;

    public async Task OnClosingAsync(CancelEventArgs e)
    {
        e.Cancel = await _dialogs.ShowMessageBoxAsync(this, "Close this dialog?", "Confirm close", MessageBoxButton.YesNo, defaultResult: false) != true;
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
