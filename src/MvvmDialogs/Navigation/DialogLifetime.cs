namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Links a dialog request to the lifetime of its owning view and host.
/// </summary>
public class DialogLifetime : IDisposable
{
    private readonly IView _owner;
    private readonly CancellationTokenSource _source;

    /// <summary>
    /// Starts observing the owner and the host cancellation token.
    /// </summary>
    /// <param name="owner">The view that owns the request.</param>
    /// <param name="hostLifetime">The token canceled when the host closes.</param>
    /// <exception cref="ArgumentNullException">The owner is null.</exception>
    public DialogLifetime(IView owner, CancellationToken hostLifetime)
    {
        _owner = owner.CheckNotNull();
        _source = CancellationTokenSource.CreateLinkedTokenSource(hostLifetime);
        _owner.Closed += OwnerClosed;
    }

    /// <summary>
    /// Gets the token canceled by owner closure or host cancellation.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The lifetime has been disposed.</exception>
    public CancellationToken Token => _source.Token;

    // End the request even when its window remains open.
    private void OwnerClosed(object? sender, EventArgs args) => _source.Cancel();

    // Retirement of the source is expected once navigation has committed.
    internal void StopObservingOwner() => _owner.Closed -= OwnerClosed;

    /// <summary>
    /// Stops observing the owner and releases the linked cancellation source.
    /// </summary>
    public void Dispose()
    {
        StopObservingOwner();
        _source.Dispose();
    }
}
