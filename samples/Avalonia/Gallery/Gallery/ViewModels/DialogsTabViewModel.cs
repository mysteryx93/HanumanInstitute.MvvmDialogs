using HanumanInstitute.MvvmDialogs.Collections;
using MvvmDialogs.Samples;

namespace AvaloniaGallery.ViewModels;

/// <summary>
/// The Dialogs tab, which opens a modal dialog and child views, and lists the children that are open.
/// </summary>
public partial class DialogsTabViewModel : ReactiveObject
{
    private readonly IDialogService _dialogs;
    private readonly CollectionView<ChildViewModel> _children = new();
    private int _nextChild;

    public DialogsTabViewModel(IDialogService dialogs)
    {
        _dialogs = dialogs;
        var manager = dialogs.DialogManager as DialogManager;
        IsWindowed = manager?.UsesNavigation != true;
        // Desktop navigation opens each ownerless page in its own window.
        CanOpenWindow = IsWindowed || manager?.OpensWindows == true;
    }

    /// <summary>
    /// Gets or sets the main view model, which owns the dialogs that this tab opens.
    /// </summary>
    public MainViewModel Owner { get; set; } = null!;

    /// <summary>
    /// Gets whether children open in their own windows, which the child list tracks.
    /// </summary>
    public bool IsWindowed { get; }

    public bool CanOpenWindow { get; }

    [Reactive]
    public partial string Message { get; set; } = string.Empty;

    public ICollectionView<ChildViewModel> Children => _children;

    public bool HasChild => Children.Count > 0;

    [ReactiveCommand]
    private async Task OpenModalAsync()
    {
        var modal = _dialogs.CreateViewModel<ModalDialogViewModel>();
        try
        {
            Message = modal.DescribeResult(await _dialogs.ShowDialogAsync(Owner, modal));
        }
        catch (OperationCanceledException)
        {
            Message = "The owner closed.";
        }
    }

    // Shows a child without waiting for its presentation.
    [ReactiveCommand]
    private void ShowChild()
    {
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

    // Start the sibling pages in this gallery's window.
    [ReactiveCommand]
    private void ShowSiblingPages() => _dialogs.Show(Owner, new SiblingPageViewModel(_dialogs));

    // Shows a gallery without an owner, which opens it in a new window.
    [ReactiveCommand]
    private void NewWindow() => _dialogs.Show(null, _dialogs.CreateViewModel<MainViewModel>(), NavigationAction.NewWindow);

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
        if (Children.CurrentItem is { } child)
        {
            _dialogs.Close(child);
        }
    }

    // Requests closure of the gallery and its owned windows.
    [ReactiveCommand]
    private void CloseAll() => _dialogs.Close(Owner);

    // Creates and tracks the child before its view starts loading.
    private ChildViewModel CreateTrackedChild()
    {
        var child = _dialogs.CreateViewModel<ChildViewModel>();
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
