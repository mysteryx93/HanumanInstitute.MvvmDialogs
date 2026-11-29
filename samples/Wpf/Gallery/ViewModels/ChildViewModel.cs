using System.Diagnostics;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace WpfGallery.ViewModels;

/// <summary>
/// Opens child views and handles close confirmation and elapsed time.
/// </summary>
public partial class ChildViewModel(IDialogService dialogs)
    : ReactiveObject, ICloseable, IViewLoaded, IViewClosing, IViewClosed
{
    private IDisposable? _clock;
    private long _openedAt;
    private int _nextChild;

    public string OpenDuration => _clock == null ? string.Empty : $"Open for {Stopwatch.GetElapsedTime(_openedAt):hh\\:mm\\:ss}";

    [Reactive]
    public partial string Title { get; set; } = string.Empty;

    [Reactive]
    public partial bool ConfirmClose { get; set; }

    /// <summary>
    /// Reports how the modal opened by this view ended.
    /// </summary>
    [Reactive]
    public partial string? OwnedDialogResult { get; set; }

    // Opens a modal owned by this page or window.
    [ReactiveCommand]
    private async Task OpenModalAsync()
    {
        var modal = dialogs.CreateViewModel<ModalDialogViewModel>();
        modal.Owner = this;
        OwnedDialogResult = null;
        try
        {
            var result = await dialogs.ShowDialogAsync(this, modal);
            OwnedDialogResult = result == true ? "Modal accepted." :
                result == false ? "Modal cancelled." :
                "Modal dismissed.";
        }
        catch (OperationCanceledException)
        {
            OwnedDialogResult = "Modal interrupted.";
        }
    }

    [ReactiveCommand]
    private void OpenChild()
    {
        var child = dialogs.CreateViewModel<ChildViewModel>();
        child.Title = $"{Title}.{++_nextChild}";
        dialogs.Show(this, child);
    }

    public event EventHandler? RequestClose;

    public event EventHandler? Closed;

    [ReactiveCommand]
    private void Close() => RequestClose?.Invoke(this, EventArgs.Empty);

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

    public async Task OnClosingAsync(CancelEventArgs e)
    {
        e.Cancel = await dialogs.ShowMessageBoxAsync(this, $"Close {Title}?", "Confirm close", MessageBoxButton.YesNo, defaultResult: false) != true;
    }

    public void OnClosed()
    {
        _clock?.Dispose();
        _clock = null;
        Closed?.Invoke(this, EventArgs.Empty);
    }
}
