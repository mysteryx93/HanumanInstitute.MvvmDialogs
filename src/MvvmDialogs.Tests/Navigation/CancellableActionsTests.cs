namespace HanumanInstitute.MvvmDialogs.Tests.Navigation;

public class CancellableActionsTests
{
    private readonly CancellableActions _actions = new();

    [Fact]
    public async Task RunAsync_DispatcherUsesDifferentContextInstance_DeliversPostedChangeOnce()
    {
        var posted = new Queue<Action>();
        var dispatcher = new Mock<SynchronizationContext>();
        dispatcher.Setup(x => x.Post(It.IsAny<SendOrPostCallback>(), It.IsAny<object?>()))
            .Callback<SendOrPostCallback, object?>((callback, state) => posted.Enqueue(() => callback(state)));
        var previous = SynchronizationContext.Current;
        CancellableActions actions;
        try
        {
            SynchronizationContext.SetSynchronizationContext(dispatcher.Object);
            actions = new CancellableActions();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
        var changes = 0;
        actions.Changed += (_, _) => changes++;

        await actions.RunAsync(() => Task.CompletedTask, () => { });
        Assert.Equal(0, changes);
        posted.Dequeue()();

        Assert.Equal(1, changes);
        Assert.Empty(posted);
    }

    [Fact]
    public async Task CancelLast_SeparateRegistries_OnlyDismissesMatchingRegistry()
    {
        var other = new CancellableActions();
        var first = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var second = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstRun = _actions.RunAsync(() => first.Task, () => first.SetResult(1));
        var secondRun = other.RunAsync(() => second.Task, () => second.SetResult(2));

        var cancelled = _actions.CancelLast();

        Assert.True(cancelled);
        Assert.Equal(1, await firstRun.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Equal(1, other.Count);
        Assert.False(secondRun.IsCompleted);
        Assert.True(other.CancelLast());
        Assert.Equal(2, await secondRun.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RunAsync_WhenActionThrows_RemovesCallback()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => _actions.RunAsync<int>(
            () => throw new InvalidOperationException("show failed"),
            () => { }));

        Assert.Equal(0, _actions.Count);
    }

    [Fact]
    public async Task RunAsync_WhenActionCompletes_RemovesCallback()
    {
        var result = await _actions.RunAsync(() => Task.FromResult(7), () => { });

        Assert.Equal(7, result);
        Assert.Equal(0, _actions.Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CancelLast_SynchronousCompletion_LeavesEarlierRegistration(bool sameCallback)
    {
        var outer = new TaskCompletionSource<int>();
        var inner = new TaskCompletionSource<int>();
        var calls = 0;
        void Dismiss()
        {
            calls++;
            inner.TrySetResult(42);
        }
        var previous = _actions.RunAsync(() => outer.Task, sameCallback ? Dismiss : () => outer.TrySetResult(-1));
        var current = _actions.RunAsync(() => inner.Task, Dismiss);

        var dismissed = _actions.CancelLast();
        inner.TrySetResult(0);

        Assert.True(dismissed);
        Assert.Equal(42, await current);
        Assert.Equal(1, calls);
        Assert.Equal(1, _actions.Count);
        Assert.True(outer.TrySetResult(1));
        await previous;
        Assert.False(_actions.Any);
    }

    [Fact]
    public async Task CancelLast_WhenDismissedIsVetoed_AllowsAnotherAttempt()
    {
        var calls = 0;
        var gate = new TaskCompletionSource<int>();
        var run = _actions.RunAsync(() => gate.Task, () => calls++);

        var first = _actions.CancelLast();
        var second = _actions.CancelLast();
        var remaining = _actions.Count;
        gate.SetResult(0);
        await run;

        Assert.True(first);
        Assert.True(second);
        Assert.Equal(2, calls);
        Assert.Equal(1, remaining);
        Assert.Equal(0, _actions.Count);
    }

    [Fact]
    public async Task CancelLast_WhileDismissalRuns_ConsumesTheNextRequest()
    {
        var timeout = TimeSpan.FromSeconds(5);
        var cancellationToken = TestContext.Current.CancellationToken;
        var entered = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<int>();
        var gate = new TaskCompletionSource<int>();
        var calls = 0;
        var run = _actions.RunAsync(
            () => gate.Task,
            () =>
            {
                calls++;
                entered.TrySetResult(0);
                release.Task.GetAwaiter().GetResult();
            });

        var first = Task.Run(() => _actions.CancelLast());
        try
        {
            await entered.Task.WaitAsync(timeout, cancellationToken);
            var second = await Task.Run(() => _actions.CancelLast()).WaitAsync(timeout, cancellationToken);
            release.SetResult(0);
            Assert.True(second);
            Assert.True(await first.WaitAsync(timeout, cancellationToken));
            Assert.Equal(1, calls);
        }
        finally
        {
            release.TrySetResult(0);
            gate.TrySetResult(0);
            await run;
        }
        Assert.Equal(0, _actions.Count);
    }
}
