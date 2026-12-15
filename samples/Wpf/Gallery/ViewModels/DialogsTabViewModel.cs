using HanumanInstitute.MvvmDialogs.Collections;

namespace WpfGallery.ViewModels;

/// <summary>
/// The Dialogs tab, which opens a modal dialog and child views, and lists the children that are open.
/// </summary>
public partial class DialogsTabViewModel(IDialogService dialogs) : ReactiveObject
{
    private readonly CollectionView<ChildViewModel> _children = new();
    private int _nextChild;

    /// <summary>
    /// Gets or sets the main view model, which owns the dialogs that this tab opens.
    /// </summary>
    public INotifyPropertyChanged Owner { get; set; } = null!;

    [Reactive]
    public partial string Message { get; set; } = string.Empty;

    public ICollectionView<ChildViewModel> Children => _children;

    public bool HasChild => Children.Count > 0;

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

    // Blocks until the modal closes.
    [ReactiveCommand]
    private void OpenModalSync()
    {
        var modal = dialogs.CreateViewModel<ModalDialogViewModel>();
        Message = modal.DescribeResult(dialogs.ShowDialog(Owner, modal));
    }

    // Shows a child without waiting for its presentation.
    [ReactiveCommand]
    private void ShowChild()
    {
        var child = CreateTrackedChild();
        try
        {
            dialogs.Show(Owner, child);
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
    private async Task ShowChildAndWaitAsync()
    {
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

    // Opens a separate gallery with its own view models.
    [ReactiveCommand]
    private void NewWindow() => dialogs.Show(null, dialogs.CreateViewModel<MainViewModel>());

    [ReactiveCommand]
    private void ActivateChild()
    {
        if (Children.CurrentItem is { } child && dialogs.Activate(child))
        {
            Message = "Focus requested.";
        }
    }

    // Leaves the current reference intact if the child declines.
    [ReactiveCommand]
    private void CloseChild()
    {
        if (Children.CurrentItem is { } child)
        {
            dialogs.Close(child);
        }
    }

    // Requests closure of the gallery and its owned windows.
    [ReactiveCommand]
    private void CloseAll() => dialogs.Close(Owner);

    // Creates and tracks the child before its view starts loading.
    private ChildViewModel CreateTrackedChild()
    {
        var child = dialogs.CreateViewModel<ChildViewModel>();
        child.Title = $"Child {++_nextChild}";
        TrackChild(child);
        return child;
    }

    // Releases the child regardless of which side closed it.
    private void ChildClosed(object? sender, EventArgs e) => ReleaseChild((ChildViewModel)sender!);

    /// <summary>
    /// Tracks a child while it appears in the gallery's child selector.
    /// </summary>
    /// <param name="child">The child to track.</param>
    public void TrackChild(ChildViewModel child)
    {
        child.Closed += ChildClosed;
        _children.Add(child);
        Children.CurrentItem = child;
        this.RaisePropertyChanged(nameof(HasChild));
    }

    // Detaches the close handler and removes the child from the selector.
    private void ReleaseChild(ChildViewModel child)
    {
        child.Closed -= ChildClosed;
        _children.Remove(child);
        this.RaisePropertyChanged(nameof(HasChild));
    }
}
