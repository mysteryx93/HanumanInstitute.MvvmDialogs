namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

public class CancellableActionsTests
{
    private readonly CancellableActions _actions = new();

    [Fact]
    public async Task CancelLast_SeparateRegistries_OnlyDismissesMatchingRegistry()
    {
        var other = new CancellableActions();
        var first = new TaskCompletionSource<int>();
        var second = new TaskCompletionSource<int>();
        var firstRun = _actions.RunAsync(() => first.Task, () => first.SetResult(1));
        var secondRun = other.RunAsync(() => second.Task, () => second.SetResult(2));

        var cancelled = _actions.CancelLast();

        Assert.True(cancelled);
        Assert.Equal(1, await firstRun);
        Assert.Equal(1, other.Count);
        Assert.False(secondRun.IsCompleted);
        other.CancelLast();
        Assert.Equal(2, await secondRun);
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

    [Fact]
    public async Task CancelLast_WhenCancelCompletesSynchronously_DoesNotRemoveOtherCallbacks()
    {
        var extraCalled = false;
        var extra = new TaskCompletionSource<int>();
        var extraRun = _actions.RunAsync(() => extra.Task, () => extraCalled = true);

        var inner = new TaskCompletionSource<int>();
        var run = _actions.RunAsync(() => inner.Task, () => inner.TrySetResult(42));

        var cancelled = _actions.CancelLast();
        inner.TrySetResult(0);
        var result = await run;
        var remaining = _actions.Count;
        extra.SetResult(0);
        await extraRun;

        Assert.True(cancelled);
        Assert.Equal(42, result);
        Assert.False(extraCalled);
        Assert.Equal(1, remaining);
        Assert.Equal(0, _actions.Count);
    }

    [Fact]
    public async Task CancelLast_WhenSameCallbackRegisteredTwice_DoesNotRemoveEarlierRegistration()
    {
        var extra = new TaskCompletionSource<int>();
        var inner = new TaskCompletionSource<int>();
        var cancelCalls = 0;
        Action cancel = () =>
        {
            cancelCalls++;
            inner.TrySetResult(42);
        };

        var extraRun = _actions.RunAsync(() => extra.Task, cancel);
        var run = _actions.RunAsync(() => inner.Task, cancel);

        var cancelled = _actions.CancelLast();
        inner.TrySetResult(0);
        var result = await run;
        var remaining = _actions.Count;
        extra.SetResult(0);
        await extraRun;

        Assert.True(cancelled);
        Assert.Equal(42, result);
        Assert.Equal(1, cancelCalls);
        Assert.Equal(1, remaining);
        Assert.Equal(0, _actions.Count);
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
