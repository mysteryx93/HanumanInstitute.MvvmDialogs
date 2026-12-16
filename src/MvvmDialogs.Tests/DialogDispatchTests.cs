namespace HanumanInstitute.MvvmDialogs.Tests;

public class DialogDispatchTests
{
    [Fact]
    public async Task DispatchAsync_Inline_ReturnsCompletedTask()
    {
        IDialogManager manager = new FakeDialogManager();

        var result = manager.DispatchAsync(() => 42);

        Assert.True(result.IsCompletedSuccessfully);
        Assert.Equal(42, await result);
    }

    [Fact]
    public async Task DispatchAsync_QueuedTaskResult_ReturnsCallbackTask()
    {
        var queue = new Queue<Action>();
        IDialogManager manager = new DispatchingManager(queue.Enqueue);
        var callback = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);

        var result = manager.DispatchAsync(() => callback.Task);
        Assert.False(result.IsCompleted);
        queue.Dequeue().Invoke();

        Assert.True(result.IsCompletedSuccessfully);
        Assert.Same(callback.Task, await result);
    }

    [Fact]
    public async Task DispatchAsync_CallbackThrows_ReturnsFaultedTask()
    {
        IDialogManager manager = new FakeDialogManager();
        var failure = new InvalidOperationException("Callback failed.");

        var result = manager.DispatchAsync<int>(() => throw failure);

        Assert.Same(failure, await Assert.ThrowsAsync<InvalidOperationException>(() => result));
    }

    [Fact]
    public async Task DispatchAsync_QueueRejectsWork_ReturnsFaultedTask()
    {
        var failure = new InvalidOperationException("Dispatcher stopped.");
        IDialogManager manager = new DispatchingManager(_ => throw failure);

        var result = manager.DispatchAsync(() => 42);

        Assert.Same(failure, await Assert.ThrowsAsync<InvalidOperationException>(() => result));
    }

    private class DispatchingManager(Action<Action> schedule) : FakeDialogManager
    {
        protected override void Dispatch(Action action) => schedule(action);
    }
}
