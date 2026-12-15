namespace HanumanInstitute.MvvmDialogs.Tests.Collections;

public class QueuedSynchronizationContext : SynchronizationContext, IDisposable
{
    private readonly SynchronizationContext? _previous = Current;
    private readonly Queue<(SendOrPostCallback Callback, object? State)> _posted = new();

    public QueuedSynchronizationContext() => SetSynchronizationContext(this);

    public override void Post(SendOrPostCallback callback, object? state) => _posted.Enqueue((callback, state));

    public void Drain()
    {
        for (var count = 0; count < 10 && _posted.TryDequeue(out var work); count++)
        {
            work.Callback(work.State);
        }
        Assert.Empty(_posted);
    }

    public void Dispose() => SetSynchronizationContext(_previous);
}
