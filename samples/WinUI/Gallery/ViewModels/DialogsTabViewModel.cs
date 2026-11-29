namespace WinUIGallery.ViewModels;

/// <summary>
/// Navigates to pages and reports modal page results.
/// </summary>
public partial class DialogsTabViewModel(IDialogService dialogs) : ObservableObject
{
    internal INotifyPropertyChanged Owner { get; set; } = null!;
    private int _nextChild;

    [ObservableProperty]
    public partial string Message { get; set; } = string.Empty;

    [RelayCommand]
    private async Task ModalAsync()
    {
        var modal = dialogs.CreateViewModel<ModalDialogViewModel>();
        try
        {
            var result = await dialogs.ShowDialogAsync(Owner, modal);
            Message = $"Modal: {ToResultText(result)}";
        }
        catch (OperationCanceledException)
        {
            Message = "The dialog's owner closed.";
        }
    }

    [RelayCommand]
    private void Open()
    {
        var child = dialogs.CreateViewModel<ChildViewModel>();
        child.Title = $"Page {++_nextChild}";
        dialogs.Show(Owner, child);
    }

    // Formats the three outcomes of a modal dialog.
    private static string ToResultText(bool? result) =>
        result == true ? "Accepted." :
        result == false ? "Cancelled." :
        "Dismissed.";
}
