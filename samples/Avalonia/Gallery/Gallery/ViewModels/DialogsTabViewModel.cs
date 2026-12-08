using HanumanInstitute.MvvmDialogs.Collections;

namespace AvaloniaGallery.ViewModels;

public partial class DialogsTabViewModel : ReactiveObject
{
    private readonly IDialogService _dialogs;

    internal MainViewModel Owner { get; set; } = null!;

    public DialogsTabViewModel(IDialogService dialogs)
    {
        _dialogs = dialogs;
        IsWindowed = (dialogs.DialogManager as DialogManager)?.NavigationManager == null;
    }

    private int _nextChild;

    public bool IsWindowed { get; }

    [Reactive]
    public partial string Message { get; set; } = string.Empty;

    private readonly CollectionView<ChildViewModel> _children = new();

    public ICollectionView<ChildViewModel> Children => _children;

    public bool HasChild => Children.Count > 0;

    // Requests closure of the gallery and its owned windows.
    [ReactiveCommand]
    private void CloseAllAndQuit() => _dialogs.Close(Owner);

    [ReactiveCommand]
    private async Task ShowEntryAsync()
    {
        var dialog = _dialogs.CreateViewModel<EntryViewModel>();
        try
        {
            var result = await _dialogs.ShowDialogAsync(Owner, dialog);
            Message = result == true ? $"Accepted: {dialog.Text}" : result == false ? "Cancelled." : "Dismissed.";
        }
        catch (OperationCanceledException)
        {
            Message = "The dialog's owner closed.";
        }
    }

    [ReactiveCommand]
    private void OpenChild()
    {
        if (!IsWindowed && HasChild)
        {
            return;
        }
        var child = CreateTrackedChild();
        try
        {
            _dialogs.Show(Owner, child);
        }
        catch
        {
            ReleaseChild(child);
            Message = "The child could not open.";
            throw;
        }
    }

    // Shows a child and reports when its presentation has finished.
    [ReactiveCommand]
    private async Task ShowChildAsync()
    {
        if (!IsWindowed && HasChild)
        {
            return;
        }
        var child = CreateTrackedChild();
        Message = "Presenting…";
        try
        {
            await child.PresentAsync(Owner);
            Message = $"{child.Title} presented.";
        }
        catch (OperationCanceledException)
        {
            ReleaseChild(child);
            Message = "Presentation canceled.";
        }
        catch
        {
            ReleaseChild(child);
            Message = "The child could not open.";
            throw;
        }
    }

    // Creates and tracks the child before its view starts loading.
    private ChildViewModel CreateTrackedChild()
    {
        var child = _dialogs.CreateViewModel<ChildViewModel>();
        child.Title = $"Child {++_nextChild}";
        TrackChild(child);
        return child;
    }

    [ReactiveCommand]
    private void ActivateChild()
    {
        if (Children.CurrentItem is { } child && _dialogs.Activate(child))
        {
            Message = "Focus requested.";
        }
    }

    // Leaves the current reference intact if the child declines.
    [ReactiveCommand]
    private void CloseChild()
    {
        var child = Children.CurrentItem;
        if (child != null)
        {
            _dialogs.Close(child);
        }
    }

    // Releases the child regardless of which side closed it.
    private void ChildClosed(object? sender, EventArgs e) => ReleaseChild((ChildViewModel)sender!);

    // Tracks a child while it appears in the gallery's child selector.
    internal void TrackChild(ChildViewModel child)
    {
        child.Closed += ChildClosed;
        _children.Add(child);
        Children.CurrentItem = child;
        this.RaisePropertyChanged(nameof(HasChild));
    }

    // Detaches the close handler and removes the child from the window list.
    private void ReleaseChild(ChildViewModel child)
    {
        child.Closed -= ChildClosed;
        _children.Remove(child);
        this.RaisePropertyChanged(nameof(HasChild));
    }
}
