using HanumanInstitute.MvvmDialogs.Maui.Toolkit;
using MvvmDialogs.Samples;

namespace MauiGallery.ViewModels;

/// <summary>
/// The Dialogs tab, which opens a modal dialog and child views, and lists the children that are open.
/// </summary>
public partial class DialogsTabViewModel(IDialogService dialogs) : ReactiveObject
{
    private int _nextChild;

    /// <summary>
    /// Gets or sets the main view model, which owns the dialogs that this tab opens.
    /// </summary>
    public INotifyPropertyChanged Owner { get; set; } = null!;

    // Desktop opens each ownerless page in its own window.
    public bool CanOpenWindow { get; } = (dialogs.DialogManager as DialogManager)?.OpensWindows == true;

    [Reactive]
    public partial string Message { get; set; } = string.Empty;

    [ReactiveCommand]
    private async Task OpenModalAsync()
    {
        var modal = dialogs.CreateViewModel<ModalDialogViewModel>();
        try
        {
            Message = modal.DescribeResult(await dialogs.ShowDialogAsync(Owner, modal));
        }
        catch (OperationCanceledException)
        {
            Message = "The owner closed.";
        }
    }

    // Shows a child page without waiting for its presentation.
    [ReactiveCommand]
    private void ShowChild() => dialogs.Show(Owner, CreateChild());

    // Shows a child page and reports when its presentation has finished.
    [ReactiveCommand]
    private async Task ShowChildAndWaitAsync()
    {
        var child = CreateChild();
        Message = "Presenting…";
        try
        {
            await child.PresentAsync(Owner);
            Message = $"{child.Title} presented.";
        }
        catch (OperationCanceledException)
        {
            Message = "Presentation canceled.";
        }
    }

    // Creates a numbered child page.
    private ChildViewModel CreateChild()
    {
        var child = dialogs.CreateViewModel<ChildViewModel>();
        child.Title = $"Child {++_nextChild}";
        return child;
    }

    // Start the sibling pages in this gallery's window.
    [ReactiveCommand]
    private void ShowSiblingPages() => dialogs.Show(Owner, new SiblingPageViewModel(dialogs));

    // Shows a gallery without an owner, which opens it in a new window.
    [ReactiveCommand]
    private void NewWindow() => dialogs.Show(null, dialogs.CreateViewModel<MainViewModel>(), NavigationAction.NewWindow);

    [ReactiveCommand]
    private async Task PopupAsync()
    {
        var result = await dialogs.ShowPopupAsync(Owner, dialogs.CreateViewModel<PopupDemoViewModel>());
        Message = result == true ? "Popup accepted." : result == false ? "Popup cancelled." : "Popup dismissed.";
    }
}
