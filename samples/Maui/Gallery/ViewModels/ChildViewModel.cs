using System.Diagnostics;
using Microsoft.Maui.Dispatching;

namespace MauiGallery.ViewModels;

/// <summary>
/// Opens child views and handles close confirmation and elapsed time.
/// </summary>
public partial class ChildViewModel(IDialogService dialogs)
    : ReactiveObject, ICloseable, IViewLoaded, IViewClosing, IViewClosed
{
    private IDispatcherTimer? _clock;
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

    [ReactiveCommand]
    private void Close() => RequestClose?.Invoke(this, EventArgs.Empty);

    public void OnLoaded()
    {
        if (_clock == null)
        {
            _openedAt = Stopwatch.GetTimestamp();
            _clock = Dispatcher.GetForCurrentThread()!.CreateTimer();
            _clock.Interval = TimeSpan.FromMilliseconds(250);
            _clock.Tick += ReportDuration;
            _clock.Start();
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
        if (_clock is { } clock)
        {
            clock.Stop();
            clock.Tick -= ReportDuration;
        }
        _clock = null;
    }

    // Updates the duration binding on the UI thread.
    private void ReportDuration(object? sender, EventArgs args) => this.RaisePropertyChanged(nameof(OpenDuration));
}
