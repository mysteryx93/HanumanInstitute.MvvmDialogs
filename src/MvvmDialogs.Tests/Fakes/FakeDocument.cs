namespace HanumanInstitute.MvvmDialogs.Tests.Collections;

public class FakeDocument : INotifyPropertyChanged, IViewLoaded, IViewClosing, IViewClosed, IActivable, ICloseable
{
    public int Loads { get; private set; }
    public int Closes { get; private set; }
    public int Confirmations { get; private set; }
    public bool Visible { get; set; } = true;
    public bool FailLoad { get; set; }
    public bool CloseOnLoad { get; set; }
    public Exception? CloseFailure { get; set; }
    public Task<bool>? CloseReply { get; set; }

    public event PropertyChangedEventHandler? PropertyChanged
    {
        add { }
        remove { }
    }

    public event EventHandler? RequestClose;
    public event EventHandler? RequestActivate;

    public void Close() => RequestClose?.Invoke(this, EventArgs.Empty);

    public void Activate() => RequestActivate?.Invoke(this, EventArgs.Empty);

    public void OnLoaded()
    {
        if (FailLoad)
        {
            throw new InvalidOperationException("Loading failed.");
        }
        Loads++;
        if (CloseOnLoad)
        {
            Close();
        }
    }

    public void OnClosing(CancelEventArgs e)
    {
        Confirmations++;
        e.Cancel = CloseReply != null;
    }

    public async Task OnClosingAsync(CancelEventArgs e) => e.Cancel = !await CloseReply!;

    public void OnClosed()
    {
        Closes++;
        if (CloseFailure != null)
        {
            throw CloseFailure;
        }
    }
}
