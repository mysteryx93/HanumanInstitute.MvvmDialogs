using HanumanInstitute.MvvmDialogs.Collections;

namespace WpfGallery.ViewModels;

/// <summary>
/// Opens modal dialogs and tracks independent child windows.
/// </summary>
public partial class DialogsTabViewModel(IDialogService dialogs) : ReactiveObject
{
    internal INotifyPropertyChanged Owner { get; set; } = null!;
    private int _nextChild;

    [Reactive]
    public partial string Message { get; set; } = string.Empty;

    private readonly CollectionView<ChildViewModel> _children = new();

    public ICollectionView<ChildViewModel> Children => _children;

    public bool HasChild => Children.Count > 0;

    [ReactiveCommand]
    private async Task ModalAsync()
    {
        var result = await dialogs.ShowDialogAsync(Owner, dialogs.CreateViewModel<ModalDialogViewModel>());
        Message = $"Modal: {ToResultText(result)}";
    }

    [ReactiveCommand]
    private void Sync()
    {
        var result = dialogs.ShowDialog(Owner, dialogs.CreateViewModel<ModalDialogViewModel>());
        Message = $"Synchronous modal: {ToResultText(result)}";
    }

    [ReactiveCommand]
    private void Activate()
    {
        if (Children.CurrentItem is { } child && dialogs.Activate(child))
        {
            Message = "Focus requested.";
        }
    }

    [ReactiveCommand]
    private void Close()
    {
        var child = Children.CurrentItem;
        if (child != null)
        {
            dialogs.Close(child);
        }
    }

    // The gallery owns the full document tree.
    [ReactiveCommand]
    private void CloseAllAndQuit() => dialogs.Close(Owner);

    [ReactiveCommand]
    private void Open()
    {
        var title = $"Child {++_nextChild}";
        var window = dialogs.CreateViewModel<ChildViewModel>();
        window.Title = title;
        TrackChild(window);
        try
        {
            dialogs.Show(Owner, window);
        }
        catch
        {
            ReleaseWindow(window);
            Message = "The child could not open.";
            throw;
        }
    }

    private void WindowClosed(object? sender, EventArgs e) => ReleaseWindow((ChildViewModel)sender!);

    // Tracks a child while it appears in the gallery's child selector.
    internal void TrackChild(ChildViewModel child)
    {
        child.Closed += WindowClosed;
        _children.Add(child);
        Children.CurrentItem = child;
        this.RaisePropertyChanged(nameof(HasChild));
    }

    // Detaches the close handler and removes the child from the window list.
    private void ReleaseWindow(ChildViewModel window)
    {
        window.Closed -= WindowClosed;
        _children.Remove(window);
        this.RaisePropertyChanged(nameof(HasChild));
    }

    // Formats the three outcomes of a modal dialog.
    private static string ToResultText(bool? result) =>
        result == true ? "Accepted." :
        result == false ? "Cancelled." :
        "Dismissed.";
}
