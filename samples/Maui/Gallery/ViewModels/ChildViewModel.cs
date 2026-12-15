using System.Diagnostics;
using HanumanInstitute.MvvmDialogs.Collections;
using MvvmDialogs.Samples;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace MauiGallery.ViewModels;

/// <summary>
/// A child view that shows how long it has been open, and opens a modal dialog or its own children.
/// </summary>
public partial class ChildViewModel
    : ReactiveObject, ICloseable, IViewLoaded, IViewClosing, IViewClosed, IAppPage
{
    private readonly IDialogService _dialogs;
    private IDisposable? _clock;
    private long _openedAt;
    private int _nextChild;

    public ChildViewModel(IDialogService dialogs)
    {
        _dialogs = dialogs;
        if ((dialogs.DialogManager as DialogManager)?.OpensWindows == true)
        {
            HistoryOptions.Add(NavigationAction.NewWindow, "New window");
        }
    }

    public event EventHandler? RequestClose;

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

    /// <summary>
    /// Gets the history choices this host supports. Only hosts that open windows offer a new window.
    /// </summary>
    public ListItemCollectionView<NavigationAction> HistoryOptions { get; } = new()
    {
        { NavigationAction.Push, "Push" },
        { NavigationAction.Replace, "Replace" },
        { NavigationAction.Reset, "Reset" }
    };

    private NavigationAction History => HistoryOptions.CurrentItem?.Value ?? NavigationAction.Push;

    // Shows a nested page with the selected history choice.
    [ReactiveCommand]
    private void ShowChild() => _dialogs.Show(this, CreateChild(), History);

    // Shows a nested page and waits for its presentation.
    [ReactiveCommand]
    private async Task ShowChildAndWaitAsync()
    {
        var child = CreateChild();
        try
        {
            await child.PresentAsync(this, History);
        }
        catch (OperationCanceledException)
        {
            Status = "Presentation canceled.";
        }
    }

    // Creates a numbered nested child.
    private ChildViewModel CreateChild()
    {
        var child = _dialogs.CreateViewModel<ChildViewModel>();
        child.Title = $"{Title}.{++_nextChild}";
        return child;
    }

    // Opens a modal owned by this page.
    [ReactiveCommand]
    private async Task OpenModalAsync()
    {
        var modal = _dialogs.CreateViewModel<ModalDialogViewModel>();
        modal.Owner = this;
        try
        {
            Status = modal.DescribeResult(await _dialogs.ShowDialogAsync(this, modal));
        }
        catch (OperationCanceledException)
        {
            Status = "The owner closed.";
        }
    }

    [ReactiveCommand]
    private void Close() => RequestClose?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Shows this page and updates its status when presentation completes.
    /// </summary>
    /// <param name="owner">The view model that owns this child.</param>
    /// <param name="history">How the navigation history changes, or null for the default.</param>
    public async Task PresentAsync(INotifyPropertyChanged owner, NavigationAction? history = null)
    {
        Status = "Presenting…";
        await _dialogs.ShowAsync(owner, this, history);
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
        e.Cancel = await _dialogs.ShowMessageBoxAsync(this, $"Close {Title}?", "Confirm close", MessageBoxButton.YesNo, defaultResult: false) != true;

    public void OnClosed()
    {
        _clock?.Dispose();
        _clock = null;
    }
}
