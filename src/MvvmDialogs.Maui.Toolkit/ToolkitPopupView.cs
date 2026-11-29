using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Views;

namespace HanumanInstitute.MvvmDialogs.Maui.Toolkit;

// Adapts one native popup to the dialog manager's view lifecycle.
internal class ToolkitPopupView(Page page, IPopupOptions? options, CancellationToken lifetime) : IView
{
    private readonly Popup<bool?> _popup = new();
    private readonly TaskCompletionSource _opened = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<bool?> _close = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public object RefObj => _popup;
    public INotifyPropertyChanged? ViewModel => _popup.BindingContext as INotifyPropertyChanged;
    public bool IsVisible { get; private set; }
    public bool IsEnabled { get => _popup.IsEnabled; set => _popup.IsEnabled = value; }
    public bool ClosingConfirmed { get; set; }
    internal bool? Result { get; private set; }

    public event EventHandler? Loaded;
    public event EventHandler<CancelEventArgs>? Closing;
    public event EventHandler? Closed;

    public void Initialize(INotifyPropertyChanged viewModel, ViewDefinition viewDef) =>
        InitializeExisting(viewModel, viewDef.Create());

    public void InitializeExisting(INotifyPropertyChanged viewModel, object view)
    {
        _popup.Content = view as View ??
                         throw new TypeLoadException("A MAUI Toolkit popup must be mapped to a MAUI View.");
        _popup.BindingContext = viewModel;
    }

    public async Task ShowDialogAsync(IView owner)
    {
        using var wait = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
        _popup.Opened += PopupOpened;
        _popup.Closed += PopupClosed;
        try
        {
            wait.Token.ThrowIfCancellationRequested();
            var shown = page.ShowPopupAsync<bool?>(_popup, options, wait.Token);
            var requested = _close.Task.WaitAsync(wait.Token);
            if (await Task.WhenAny(shown, requested) == requested && !shown.IsCompleted)
            {
                var result = await requested;
                // A model can request close while the native presentation is still opening.
                var opening = _opened.Task.WaitAsync(wait.Token);
                if (await Task.WhenAny(shown, opening) == opening && !shown.IsCompleted)
                {
                    await opening;
                    try
                    {
                        await _popup.CloseAsync(result);
                    }
                    catch (PopupNotFoundException) when (_popup.Window == null)
                    {
                        // A simultaneous native dismissal already removed this popup.
                    }
                }
            }
            Result = (await shown).Result;
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
        {
            // Canceling the Toolkit wait does not dismiss a popup that is already attached.
            if (_popup.Window != null)
            {
                try
                {
                    await _popup.CloseAsync(null, CancellationToken.None);
                }
                catch (InvalidPopupOperationException) when (!IsVisible || _popup.Window == null)
                {
                    // Native navigation may have already detached the popup during teardown.
                }
            }
            throw;
        }
        finally
        {
            wait.Cancel();
            _popup.Opened -= PopupOpened;
            _popup.Closed -= PopupClosed;
            PopupClosed(this, EventArgs.Empty);
        }
    }

    public void Close()
    {
        if (_close.Task.IsCompleted)
        {
            return;
        }

        if (!ClosingConfirmed)
        {
            var args = new CancelEventArgs();
            Closing?.Invoke(this, args);
            if (args.Cancel)
            {
                return;
            }
        }

        _close.TrySetResult((ViewModel as IModalDialogViewModel)?.DialogResult);
    }

    public void Show(IView? owner) => throw new NotSupportedException("A MAUI Toolkit popup is modal.");

    public void Activate() => _popup.Focus();

    private void PopupOpened(object? sender, EventArgs args)
    {
        IsVisible = true;
        _opened.TrySetResult();
        Loaded?.Invoke(this, args);
    }

    private void PopupClosed(object? sender, EventArgs args)
    {
        if (!IsVisible)
        {
            return;
        }

        IsVisible = false;
        Closed?.Invoke(this, args);
    }
}
