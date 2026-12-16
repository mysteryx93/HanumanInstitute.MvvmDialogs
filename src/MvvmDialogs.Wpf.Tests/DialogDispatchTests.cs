namespace HanumanInstitute.MvvmDialogs.Wpf.Tests;

public class DialogDispatchTests
{
    [Fact]
    public async Task DispatchAsync_DispatcherShutsDown_CancelsQueuedWork()
    {
        var timeout = TimeSpan.FromSeconds(10);
        var cancellationToken = TestContext.Current.CancellationToken;
        var ready = new TaskCompletionSource<Dispatcher>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var shutdown = new ManualResetEventSlim();
        var thread = new Thread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            ready.SetResult(dispatcher);
            shutdown.Wait(timeout);
            dispatcher.InvokeShutdown();
        })
        {
            IsBackground = true
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();

        try
        {
            var manager = new DialogManager(dispatcher: await ready.Task.WaitAsync(timeout, cancellationToken));
            var pending = manager.DispatchAsync(() => 42);
            Assert.False(pending.IsCompleted);

            shutdown.Set();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending.WaitAsync(timeout, cancellationToken));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => manager.DispatchAsync(() => 42).WaitAsync(timeout, cancellationToken));
        }
        finally
        {
            shutdown.Set();
            thread.Join(timeout);
        }
    }
}
