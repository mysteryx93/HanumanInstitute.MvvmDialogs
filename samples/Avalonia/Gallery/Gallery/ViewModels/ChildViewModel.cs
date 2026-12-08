using System.Diagnostics;
using HanumanInstitute.MvvmDialogs.Avalonia.Navigation;
using ReactiveUI.Primitives.Signals;

namespace AvaloniaGallery.ViewModels;

public partial class ChildViewModel : ReactiveObject,
    ICloseable, IViewLoaded, IViewClosing, IViewClosed, IAppPage
{
    private IDisposable? _clock;
    private long _openedAt;

    public string OpenDuration => _clock == null ? string.Empty : $"Open for {Stopwatch.GetElapsedTime(_openedAt):hh\\:mm\\:ss}";

    private readonly IDialogService _dialogs;
    private readonly INavigationManager? _navigation;
    private EntryViewModel? _ownedDialog;
    private int _nextChild;

    public ChildViewModel(IDialogService dialogs)
    {
        _dialogs = dialogs;
        _navigation = (dialogs.DialogManager as DialogManager)?.NavigationManager;
        IsNavigation = _navigation != null;
        Close = ReactiveCommand.Create(() => RequestClose?.Invoke(this, EventArgs.Empty));
        OpenOwnedDialog = ReactiveCommand.CreateFromTask(OpenOwnedDialogAsync);
        OpenChild = ReactiveCommand.CreateFromTask(OpenNestedChildAsync);
    }

    public event EventHandler? RequestClose;
    public event EventHandler? Closed;

    [Reactive]
    public partial string Title { get; set; } = string.Empty;

    [Reactive]
    public partial bool ConfirmClose { get; set; }

    [Reactive]
    public partial string? OwnedDialogResult { get; set; }

    /// <summary>
    /// Gets the progress of the awaited presentation.
    /// </summary>
    [Reactive]
    public partial string? PresentationStatus { get; private set; }

    /// <summary>
    /// Gets or sets whether a nested page keeps this page in Back history.
    /// </summary>
    [Reactive]
    public partial bool KeepPageInHistory { get; set; } = true;

    public bool IsNavigation { get; }

    public RxCommandVoid Close { get; }
    public RxCommandVoid OpenOwnedDialog { get; }
    public RxCommandVoid OpenChild { get; }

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
        if (IsNavigation)
        {
            e.Cancel = !await ConfirmPageCloseAsync();
        }
        else
        {
            e.Cancel = await _dialogs.ShowMessageBoxAsync(this, $"Close {Title}?", "Confirm close", MessageBoxButton.YesNo, defaultResult: false) != true;
        }
    }

    // Uses a popup over the visible page, including an open dialog owned by this page.
    private async Task<bool> ConfirmPageCloseAsync()
    {
        var owned = _ownedDialog;
        var closingWithDialog = owned != null && ReferenceEquals(_navigation?.CurrentViewModel, owned);
        var question = closingWithDialog ? "Close the child page and this dialog?" : "Leave this page?";
        return await _dialogs.ShowMessageBoxAsync(this, question, "Confirm close", MessageBoxButton.YesNo, defaultResult: false) == true;
    }

    public void OnClosed()
    {
        _clock?.Dispose();
        _clock = null;
        Closed?.Invoke(this, EventArgs.Empty);
    }

    // Presents a nested child with the chosen history behavior.
    private async Task OpenNestedChildAsync()
    {
        var child = _dialogs.CreateViewModel<ChildViewModel>();
        child.Title = $"{Title}.{++_nextChild}";
        var options = IsNavigation ? new ShowOptions
        {
            History = KeepPageInHistory ? NavigationHistoryAction.Push : NavigationHistoryAction.Replace
        } : null;
        try
        {
            await child.PresentAsync(this, options);
        }
        catch (OperationCanceledException)
        {
            PresentationStatus = "Presentation canceled.";
        }
    }

    /// <summary>
    /// Shows this child and updates its status when presentation completes.
    /// </summary>
    internal async Task PresentAsync(INotifyPropertyChanged owner, ShowOptions? options = null)
    {
        PresentationStatus = "Presenting…";
        await _dialogs.ShowAsync(owner, this, options);
        PresentationStatus = "Presentation complete.";
    }

    // Shows a dialog owned by this child page or window.
    private async Task OpenOwnedDialogAsync()
    {
        var dialog = _dialogs.CreateViewModel<EntryViewModel>();
        dialog.ChildPage = IsNavigation ? this : null;
        _ownedDialog = dialog;
        try
        {
            var result = await _dialogs.ShowDialogAsync(this, dialog);
            OwnedDialogResult = result == true ? $"Accepted: {dialog.Text}" : result == false ? "Cancelled." : "Dismissed.";
        }
        catch (OperationCanceledException)
        {
            // The owner can close before its dialog returns a result.
        }
        finally
        {
            _ownedDialog = null;
            dialog.ChildPage = null;
        }
    }
}
