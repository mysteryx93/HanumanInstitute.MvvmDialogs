using HanumanInstitute.MvvmDialogs.Maui.Toolkit;

namespace MauiGallery.ViewModels;

/// <summary>
/// Navigates to pages and reports modal dialog and popup results.
/// </summary>
public partial class DialogsTabViewModel(IDialogService dialogs) : ReactiveObject
{
    internal INotifyPropertyChanged Owner { get; set; } = null!;
    private int _nextChild;

    [Reactive]
    public partial string Message { get; set; } = string.Empty;

    [ReactiveCommand]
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

    [ReactiveCommand]
    private async Task PopupAsync()
    {
        var popup = dialogs.CreateViewModel<PopupDemoViewModel>();
        var result = await dialogs.ShowPopupAsync(Owner, popup);
        Message = $"Popup: {ToResultText(result)}";
    }

    [ReactiveCommand]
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
