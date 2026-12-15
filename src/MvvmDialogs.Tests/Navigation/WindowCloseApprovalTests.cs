namespace HanumanInstitute.MvvmDialogs.Tests.Navigation;

public class WindowCloseApprovalTests
{
    private readonly WindowApproval _window = new();

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void OnClosing_ImmediateDecision_UsesOriginalEvent(bool approved, bool cancel)
    {
        _window.Decision = Task.FromResult(approved);

        var cancelled = _window.OnClosing();

        Assert.Equal(cancel, cancelled);
        Assert.Empty(_window.CloseAttempts);
    }

    [Fact]
    public async Task OnClosing_PendingApproval_CancelsRepeatedEventsUntilApproved()
    {
        var decision = _window.Defer();
        var original = _window.OnClosing();

        var repeated = _window.OnClosing();
        var completion = _window.RequestCloseAsync();
        decision.SetResult(true);

        Assert.True(original);
        Assert.True(repeated);
        Assert.True(await completion.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Equal(1, _window.Confirms);
        Assert.False(Assert.Single(_window.CloseAttempts));
        Assert.False(_window.IsDeciding);
    }

    [Fact]
    public async Task RequestCloseAsync_PendingVeto_SharesDecision()
    {
        var decision = _window.Defer();
        var first = _window.RequestCloseAsync();

        var second = _window.RequestCloseAsync();
        decision.SetResult(false);

        var decisions = await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Equal([false, false], decisions);
        Assert.Equal(1, _window.Confirms);
        Assert.Empty(_window.CloseAttempts);
    }

    [Fact]
    public async Task RequestCloseAsync_Detached_NeitherAsksNorCloses()
    {
        _window.Attached = false;

        var closed = await _window.RequestCloseAsync();

        Assert.False(closed);
        Assert.Equal(0, _window.Confirms);
        Assert.Empty(_window.CloseAttempts);
    }

    [Fact]
    public async Task RequestCloseAsync_DetachedWhileDeciding_IgnoresLateApproval()
    {
        var decision = _window.Defer();
        var request = _window.RequestCloseAsync();

        _window.Attached = false;
        decision.SetResult(true);

        Assert.False(await request.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Empty(_window.CloseAttempts);
    }

    [Fact]
    public async Task RequestCloseAsync_ConfirmationFails_PropagatesAndAllowsRetry()
    {
        _window.Decision = Task.FromException<bool>(new InvalidOperationException());

        await Assert.ThrowsAsync<InvalidOperationException>(_window.RequestCloseAsync);
        _window.Decision = Task.FromResult(true);

        Assert.True(await _window.RequestCloseAsync());
        Assert.False(Assert.Single(_window.CloseAttempts));
    }

    private class WindowApproval : WindowCloseApproval
    {
        public Task<bool> Decision { get; set; } = Task.FromResult(true);
        public bool Attached { get; set; } = true;
        public int Confirms { get; private set; }
        public List<bool> CloseAttempts { get; } = [];

        public TaskCompletionSource<bool> Defer()
        {
            var decision = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            Decision = decision.Task;
            return decision;
        }

        protected override bool CanClose => Attached;

        protected override Task<bool> ConfirmCloseAsync()
        {
            Confirms++;
            return Decision;
        }

        // A native Close re-enters OnClosing. Record whether that event was cancelled.
        protected override void CloseWindow() => CloseAttempts.Add(OnClosing());
    }
}
