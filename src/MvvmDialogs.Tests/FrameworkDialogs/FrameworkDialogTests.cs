namespace HanumanInstitute.MvvmDialogs.Tests.FrameworkDialogs;

public class FrameworkDialogTests
{
    private readonly Mock<IDialogFactory> _factory = new();
    private readonly FakeDialogManager _manager;
    private readonly MessageBoxSettings _settings = new();
    private readonly FakeView _temporary = new();

    public FrameworkDialogTests() => _manager = new FakeDialogManager(_factory.Object) { DummyWindow = _temporary };

    [Fact]
    public async Task ShowFrameworkDialogAsync_MainWindowVisible_BorrowsIt()
    {
        var main = new FakeView();
        _manager.MainWindow = main;
        _factory.Setup(x => x.ShowDialogAsync(main, _settings)).ReturnsAsync(true);

        var result = await ShowAsync();

        Assert.Equal(true, result);
        Assert.Equal(0, main.CloseCount);
    }

    [Fact]
    public async Task ShowFrameworkDialogAsync_NoVisibleWindow_ReleasesTemporaryOwner()
    {
        _manager.MainWindow = new FakeView { IsVisible = false };
        _factory.Setup(x => x.ShowDialogAsync(_temporary, _settings)).ReturnsAsync(true);

        var result = await ShowAsync();

        Assert.Equal(true, result);
        Assert.Equal(1, _temporary.CloseCount);
    }

    [Fact]
    public async Task ShowFrameworkDialogAsync_FactoryFails_ReleasesTemporaryOwnerAndAllowsRetry()
    {
        _factory.SetupSequence(x => x.ShowDialogAsync(_temporary, _settings))
            .ThrowsAsync(new InvalidOperationException())
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<InvalidOperationException>(ShowAsync);

        Assert.Equal(1, _temporary.CloseCount);
        Assert.Equal(true, await ShowAsync().WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ShowFrameworkDialogAsync_SecondRequest_QueuesUnlessOverlapEnabled(bool concurrent)
    {
        _manager.AllowConcurrentDialogs = concurrent;
        var first = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _factory.SetupSequence(x => x.ShowDialogAsync(_temporary, _settings))
            .Returns(first.Task)
            .ReturnsAsync(true);

        var pending = ShowAsync();
        var second = ShowAsync();
        try
        {
            // The manager dispatches inline, so the second call has reached the queue.
            _factory.Verify(x => x.ShowDialogAsync(_temporary, _settings), Times.Exactly(concurrent ? 2 : 1));
        }
        finally
        {
            first.SetResult(false);
        }

        var results = await Task.WhenAll(pending, second).WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Equal([false, true], results);
    }

    [Fact]
    public async Task ShowFrameworkDialogAsync_ConcurrencyChangedDuringCall_ReleasesOriginalLock()
    {
        var first = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _factory.SetupSequence(x => x.ShowDialogAsync(_temporary, _settings))
            .Returns(first.Task)
            .ReturnsAsync(true);
        var pending = ShowAsync();

        _manager.AllowConcurrentDialogs = true;
        first.SetResult(false);
        Assert.Equal(false, await pending.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        _manager.AllowConcurrentDialogs = false;

        Assert.Equal(true, await ShowAsync().WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
    }

    private Task<object?> ShowAsync() => _manager.ShowFrameworkDialogAsync(null, _settings);
}
