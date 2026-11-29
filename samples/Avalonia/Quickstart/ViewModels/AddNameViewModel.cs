namespace AvaloniaQuickstart.ViewModels;

/// <summary>
/// Collects a name and reports whether the user accepted it.
/// </summary>
public partial class AddNameViewModel : ObservableObject, IModalDialogViewModel, ICloseable
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AcceptCommand))]
    public partial string Name { get; set; } = string.Empty;

    public bool? DialogResult { get; private set; }

    public event EventHandler? RequestClose;

    private bool CanAccept() => !string.IsNullOrWhiteSpace(Name);

    [RelayCommand(CanExecute = nameof(CanAccept))]
    private void Accept() => Complete(true);

    [RelayCommand]
    private void Cancel() => Complete(false);

    // Sets the result before asking the host to close.
    private void Complete(bool accepted)
    {
        DialogResult = accepted;
        RequestClose?.Invoke(this, EventArgs.Empty);
    }
}
