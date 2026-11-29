using System.Diagnostics;
using HanumanInstitute.MvvmDialogs.Avalonia.Navigation;
using ReactiveUI.Primitives.Signals;

namespace AvaloniaGallery.ViewModels;

/// <summary>
/// Opens child views and handles close confirmation and dialog results.
/// </summary>
public partial class ChildViewModel : ReactiveObject,
    ICloseable, IViewLoaded, IViewClosing, IViewClosed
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
        Back = ReactiveCommand.CreateFromTask(async () =>
        {
            if (_navigation?.CanGoBack == true)
            {
                await _navigation.GoBackAsync();
            }
        });
        OpenOwnedDialog = ReactiveCommand.CreateFromTask(OpenOwnedDialogAsync);
        OpenChild = ReactiveCommand.Create(OpenNestedChild);
    }

    public event EventHandler? RequestClose;
    public event EventHandler? Closed;

    [Reactive]
    public partial string Title { get; set; } = string.Empty;

    [Reactive]
    public partial bool ConfirmClose { get; set; }

    [Reactive]
    public partial string? OwnedDialogResult { get; set; }

    public bool IsNavigation { get; }

    public RxCommandVoid Close { get; }
    public RxCommandVoid Back { get; }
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

    private void OpenNestedChild()
    {
        var child = _dialogs.CreateViewModel<ChildViewModel>();
        child.Title = $"{Title}.{++_nextChild}";
        _dialogs.Show(this, child);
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
