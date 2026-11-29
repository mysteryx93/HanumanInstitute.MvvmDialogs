namespace HanumanInstitute.MvvmDialogs;

// Cancels a dialog request when its originating view or host window closes.
internal class DialogLifetime : IDisposable
{
    private readonly IView _owner;
    private readonly CancellationTokenSource _source;

    // Starts observing the owner before the request can enter a presentation queue.
    internal DialogLifetime(IView owner, CancellationToken hostLifetime)
    {
        _owner = owner;
        _source = CancellationTokenSource.CreateLinkedTokenSource(hostLifetime);
        _owner.Closed += OwnerClosed;
    }

    // Gets the cancellation signal for this request.
    internal CancellationToken Token => _source.Token;

    // End the request even when its window remains open.
    private void OwnerClosed(object? sender, EventArgs args) => _source.Cancel();

    public void Dispose()
    {
        _owner.Closed -= OwnerClosed;
        _source.Dispose();
    }
}
