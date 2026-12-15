namespace HanumanInstitute.MvvmDialogs.Tests;

// Minimal IView for lifetime and event tests.
public class FakeView(INotifyPropertyChanged? model = null) : IView
{
    public int CloseCount { get; private set; }
    public int ActivateCount { get; private set; }
    public bool ActivateResult { get; set; } = true;

    public void Initialize(INotifyPropertyChanged viewModel, ViewDefinition viewDef) => ViewModel = viewModel;

    public void InitializeExisting(INotifyPropertyChanged viewModel, object view) => ViewModel = viewModel;

    public object RefObj => this;

    public event EventHandler? Loaded;
    public event EventHandler<CancelEventArgs>? Closing;
    public event EventHandler? Closed;

    public INotifyPropertyChanged? ViewModel { get; private set; } = model;

    public Exception? ShowException { get; set; }

    public IView? PresentedTo { get; private set; }

    public void Show(IView? owner)
    {
        if (ShowException != null)
        {
            throw ShowException;
        }
        PresentedTo = owner;
    }

    public Task ShowDialogAsync(IView owner)
    {
        Show(owner);
        return Task.CompletedTask;
    }

    public bool Activate()
    {
        ActivateCount++;
        return ActivateResult;
    }

    public void Close()
    {
        CloseCount++;
        RaiseClosed();
    }

    public bool IsEnabled { get; set; } = true;

    public bool IsVisible { get; set; } = true;

    public bool ClosingConfirmed { get; set; }

    public void RaiseClosed() => Closed?.Invoke(this, EventArgs.Empty);

    public void RaiseLoaded() => Loaded?.Invoke(this, EventArgs.Empty);

    public void RaiseClosing(CancelEventArgs e) => Closing?.Invoke(this, e);
}
