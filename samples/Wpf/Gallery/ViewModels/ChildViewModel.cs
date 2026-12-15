using System.Diagnostics;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace WpfGallery.ViewModels;

/// <summary>
/// A child view that shows how long it has been open, and opens a modal dialog or its own children.
/// </summary>
public partial class ChildViewModel(IDialogService dialogs)
    : ReactiveObject, ICloseable, IViewLoaded, IViewClosing, IViewClosed
{
    private IDisposable? _clock;
    private long _openedAt;
    private int _nextChild;

    public event EventHandler? RequestClose;

    public event EventHandler? Closed;

    [Reactive]
    public partial string Title { get; set; } = string.Empty;

    public string OpenDuration => _clock == null ? string.Empty : $"Open for {Stopwatch.GetElapsedTime(_openedAt):hh\\:mm\\:ss}";

    /// <summary>
    /// Gets the progress of the last presentation or the result of the last modal.
    /// </summary>
    [Reactive]
    public partial string? Status { get; private set; }

    [Reactive]
    public partial bool ConfirmClose { get; set; }

    // Shows a nested child window.
    [ReactiveCommand]
    private void ShowChild() => dialogs.Show(this, CreateChild());

    // Shows a nested child window and waits for its presentation.
    [ReactiveCommand]
    private async Task ShowChildAndWaitAsync()
    {
        var child = CreateChild();
        try
        {
            await child.PresentAsync(this);
        }
        catch (OperationCanceledException)
        {
            Status = "Presentation canceled.";
        }
    }

    // Creates a numbered nested child.
    private ChildViewModel CreateChild()
    {
        var child = dialogs.CreateViewModel<ChildViewModel>();
        child.Title = $"{Title}.{++_nextChild}";
        return child;
    }

    // Opens a modal owned by this window.
    [ReactiveCommand]
    private async Task OpenModalAsync()
    {
        var modal = dialogs.CreateViewModel<ModalDialogViewModel>();
        modal.Owner = this;
        try
        {
            Status = modal.DescribeResult(await dialogs.ShowDialogAsync(this, modal));
        }
        catch (OperationCanceledException)
        {
            Status = "The owner closed.";
        }
    }

    [ReactiveCommand]
    private void Close() => RequestClose?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Shows this child and updates its status when presentation completes.
    /// </summary>
    /// <param name="owner">The view model that owns this child.</param>
    public async Task PresentAsync(INotifyPropertyChanged owner)
    {
        Status = "Presenting…";
        await dialogs.ShowAsync(owner, this);
        Status = "Presentation complete.";
    }

    public void OnLoaded()
    {
        if (_clock == null)
        {
            _openedAt = Stopwatch.GetTimestamp();
            _clock = Signal.Interval(TimeSpan.FromMilliseconds(250), RxSchedulers.MainThreadScheduler)
                .Subscribe(_ => this.RaisePropertyChanged(nameof(OpenDuration)));
            this.RaisePropertyChanged(nameof(OpenDuration));
        }
    }

    public void OnClosing(CancelEventArgs e) => e.Cancel = ConfirmClose;

    public async Task OnClosingAsync(CancelEventArgs e) =>
        e.Cancel = await dialogs.ShowMessageBoxAsync(this, $"Close {Title}?", "Confirm close", MessageBoxButton.YesNo, defaultResult: false) != true;

    public void OnClosed()
    {
        _clock?.Dispose();
        _clock = null;
        Closed?.Invoke(this, EventArgs.Empty);
    }
}
