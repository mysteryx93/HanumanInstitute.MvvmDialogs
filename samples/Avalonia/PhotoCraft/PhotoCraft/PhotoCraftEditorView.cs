using IView = HanumanInstitute.MvvmDialogs.IView;

namespace MvvmDialogs.Samples.PhotoCraft;

/// <summary>
/// Presents a document in the shared PhotoCraft process through the MvvmDialogs view lifecycle.
/// </summary>
public class PhotoCraftEditorView : IView
{
    private PhotoCraftEditorViewModel _editor = null!;
    private bool _closing;

        public object RefObj => _editor.Document;

        public INotifyPropertyChanged? ViewModel => _editor;

        public bool IsEnabled { get; set; } = true;

        public bool IsVisible { get; private set; }

        public bool ClosingConfirmed { get; set; }

        public event EventHandler? Loaded;

        public event EventHandler<CancelEventArgs>? Closing;

        public event EventHandler? Closed;

        public void Initialize(INotifyPropertyChanged viewModel, ViewDefinition viewDef) =>
        _editor = (PhotoCraftEditorViewModel)viewModel;

        public void InitializeExisting(INotifyPropertyChanged viewModel, object view) =>
        throw new NotSupportedException("The demo opens the PhotoCraft documents it controls.");

        public void Show(IView? owner) => _ = PresentAsync();

        public Task ShowDialogAsync(IView owner) =>
        throw new NotSupportedException("PhotoCraft is a modeless desktop editor.");

        public bool Activate()
    {
        if (!IsVisible || _closing)
        {
            return false;
        }
        _ = FocusAsync();
        return true;
    }

        public void Close()
    {
        if (IsVisible && !_closing)
        {
            _ = CloseAsync();
        }
    }

    // Retain the external canvas if optional setup or the first inspection fails.
    private async Task PresentAsync()
    {
        var document = _editor.Document;
        document.Disconnected += OnDisconnected;
        document.MonitoringError += OnMonitoringError;
        try
        {
            await document.OpenAsync();
        }
        catch (Exception error)
        {
            var status = $"Could not open a PhotoCraft canvas: {error.Message}";
            Finish(status);
            await _editor.ReportLaunchFailureAsync(status);
            return;
        }

        IsVisible = true;
        _editor.ReportCanvasOpened();
        string? setupStatus = null;
        try
        {
            await document.FitAsync();
        }
        catch (Exception error)
        {
            setupStatus = $"The canvas opened. PhotoCraft could not fit it to the window: {error.Message}";
        }

        if (_editor.IsClosed)
        {
            return;
        }
        try
        {
            await _editor.RefreshCanvasAsync();
        }
        catch (Exception error)
        {
            setupStatus = $"The canvas opened. Use Refresh to retry reading its state: {error.Message}";
        }
        if (!_editor.IsClosed)
        {
            Loaded?.Invoke(this, EventArgs.Empty);
            if (setupStatus != null)
            {
                _editor.ReportStatus(setupStatus);
            }
        }
    }

    // Retire a stale tab when the session confirms it has lost the canvas.
    private void OnDisconnected(object? sender, EventArgs args) =>
        Finish("This canvas closed or could no longer be verified in PhotoCraft.");

    // Keep a transient poll failure visible without retiring the tab.
    private void OnMonitoringError(object? sender, string message)
    {
        if (IsVisible && !_closing)
        {
            _editor.ReportStatus($"PhotoCraft: {message}");
        }
    }

    private async Task FocusAsync()
    {
        try
        {
            await _editor.Document.FocusAsync();
        }
        catch (Exception error)
        {
            _editor.ReportStatus($"PhotoCraft: {error.Message}");
        }
    }

    private async Task CloseAsync()
    {
        _closing = true;
        try
        {
            if (!ClosingConfirmed)
            {
                var args = new CancelEventArgs();
                Closing?.Invoke(this, args);
                if (args.Cancel)
                {
                    _editor.CancelClose("Closing was cancelled.");
                    return;
                }
            }
            _editor.ReportStatus("Confirm any unsaved changes in the PhotoCraft window.");
            if (await _editor.Document.TryCloseAsync())
            {
                Finish("The canvas is closed in PhotoCraft.");
            }
            else
            {
                _editor.CancelClose("The canvas stayed open in PhotoCraft.");
            }
        }
        catch (Exception error)
        {
            _editor.CancelClose($"PhotoCraft: {error.Message}");
        }
        finally
        {
            _closing = false;
        }
    }

    private void Finish(string status)
    {
        if (_editor.IsClosed)
        {
            return;
        }

        IsVisible = false;
        _editor.Document.Disconnected -= OnDisconnected;
        _editor.Document.MonitoringError -= OnMonitoringError;
        _editor.ReportStatus(status);
        Closed?.Invoke(this, EventArgs.Empty);
    }
}
