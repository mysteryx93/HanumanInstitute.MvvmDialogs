using CommunityToolkit.Maui.Extensions;
using CommunityToolkit.Maui.Views;

namespace HanumanInstitute.MvvmDialogs.Maui.Toolkit;

/// <summary>
/// Adapts one CommunityToolkit popup to the dialog manager's view lifecycle.
/// Each instance presents one modal popup on the supplied page.
/// </summary>
/// <param name="page">The MAUI page that presents the popup.</param>
/// <param name="options">The popup appearance and dismissal options.</param>
/// <param name="lifetime">The token canceled when the host closes.</param>
public class ToolkitPopupView(Page page, IPopupOptions? options, CancellationToken lifetime) : IView
{
    private readonly Popup<bool?> _popup = new();
    private readonly TaskCompletionSource _opened = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<bool?> _close = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <inheritdoc />
    public object RefObj => _popup;
    /// <inheritdoc />
    public INotifyPropertyChanged? ViewModel => _popup.BindingContext as INotifyPropertyChanged;
    /// <inheritdoc />
    public bool IsVisible { get; private set; }
    /// <inheritdoc />
    public bool IsEnabled { get => _popup.IsEnabled; set => _popup.IsEnabled = value; }
    /// <inheritdoc />
    public bool ClosingConfirmed { get; set; }
    /// <summary>
    /// Gets the result returned when the popup closes.
    /// </summary>
    public bool? Result { get; private set; }

    /// <inheritdoc />
    public event EventHandler? Loaded;
    /// <inheritdoc />
    public event EventHandler<CancelEventArgs>? Closing;
    /// <inheritdoc />
    public event EventHandler? Closed;

    /// <inheritdoc />
    public void Initialize(INotifyPropertyChanged viewModel, ViewDefinition viewDef) =>
        InitializeExisting(viewModel, viewDef.Create());

    /// <inheritdoc />
    public void InitializeExisting(INotifyPropertyChanged viewModel, object view)
    {
        _popup.Content = view as View ??
                         throw new TypeLoadException("A MAUI Toolkit popup must be mapped to a MAUI View.");
        _popup.BindingContext = viewModel;
    }

    /// <inheritdoc />
    /// <exception cref="OperationCanceledException">The host lifetime was canceled.</exception>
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

    /// <inheritdoc />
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

    /// <inheritdoc />
    /// <exception cref="NotSupportedException">Toolkit popups are modal.</exception>
    public void Show(IView? owner) => throw new NotSupportedException("A MAUI Toolkit popup is modal.");

    /// <inheritdoc />
    public bool Activate()
    {
        // The popup already shows above its page; focus only moves the keyboard to it.
        _popup.Focus();
        return true;
    }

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
