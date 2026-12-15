namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Links a dialog request to the lifetime of its owning view and host.
/// </summary>
public class DialogLifetime : IDisposable
{
    /// <summary>
    /// Observes a page across replacements of its view wrapper.
    /// </summary>
    internal interface IPage
    {
        /// <summary>
        /// Subscribes to the end of this opening and returns the unsubscribe action.
        /// </summary>
        Action ObserveClosure(Action closed);
    }

    private Action? _stopObserving;
    private readonly CancellationTokenSource _source;

    /// <summary>
    /// Starts observing the owner and the host cancellation token.
    /// </summary>
    /// <param name="owner">The view that owns the request.</param>
    /// <param name="hostLifetime">The token canceled when the host closes.</param>
    /// <exception cref="ArgumentNullException">The owner is null.</exception>
    public DialogLifetime(IView owner, CancellationToken hostLifetime)
    {
        owner.CheckNotNull();
        _source = CancellationTokenSource.CreateLinkedTokenSource(hostLifetime);
        if (owner is IPage page)
        {
            _stopObserving = page.ObserveClosure(_source.Cancel);
        }
        else
        {
            owner.Closed += OwnerClosed;
            _stopObserving = () => owner.Closed -= OwnerClosed;
        }
    }

    /// <summary>
    /// Gets the token canceled by owner closure or host cancellation.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The lifetime has been disposed.</exception>
    public CancellationToken Token => _source.Token;

    // End the request even when its window remains open.
    private void OwnerClosed(object? sender, EventArgs args) => _source.Cancel();

    /// <summary>
    /// Stops cancelling when the owner closes, once navigation has committed the request.
    /// </summary>
    public void StopObservingOwner() => Interlocked.Exchange(ref _stopObserving, null)?.Invoke();

    /// <summary>
    /// Stops observing the owner and releases the linked cancellation source.
    /// </summary>
    public void Dispose()
    {
        StopObservingOwner();
        _source.Dispose();
    }
}
