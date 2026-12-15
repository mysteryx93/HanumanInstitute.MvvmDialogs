using HanumanInstitute.MvvmDialogs.FileSystem;

namespace HanumanInstitute.MvvmDialogs.Tests.Navigation;

public class NavigationDialogPresenterTests
{
    private Mock<IDialogFactory> Factory { get; } = new();
    private FakeView Owner { get; } = new();

    [Fact]
    public async Task ShowFrameworkDialogAsync_OwnerReshown_ReturnsReply()
    {
        var host = new FakeNavigationSurface();
        var owner = new FakeNavigationSurface.FakePage(host);
        host.Stack.Show(owner);
        var presenter = new NavigationDialogPresenter(Task.CompletedTask, CancellationToken.None);
        var reply = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var settings = new MessageBoxSettings();
        Factory.Setup(x => x.ShowDialogAsync(owner, settings)).Returns(reply.Task);
        var pending = presenter.ShowFrameworkDialogAsync(Factory.Object, owner, settings, true);

        host.Stack.Show(new FakeNavigationSurface.FakePage(host, owner.ViewModel));
        reply.SetResult(true);

        Assert.Equal(true, await pending);
    }

    [Fact]
    public async Task DialogLifetime_ReshownOwnerCloses_CancelsRequest()
    {
        var host = new FakeNavigationSurface();
        var owner = new FakeNavigationSurface.FakePage(host);
        var replacement = new FakeNavigationSurface.FakePage(host, owner.ViewModel);
        host.Stack.Show(owner);
        using var lifetime = new DialogLifetime(owner, CancellationToken.None);
        host.Stack.Show(replacement);
        Assert.False(lifetime.Token.IsCancellationRequested);

        await host.Stack.RequestCloseAsync(replacement);

        Assert.True(lifetime.Token.IsCancellationRequested);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ShowFrameworkDialogAsync_OwnerClosed_DisposesLatePickerResultsBeforeNextRequest(bool multiple)
    {
        var presenter = new NavigationDialogPresenter(Task.CompletedTask, CancellationToken.None);
        var late = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var settings = multiple ? (FileDialogSettings)new OpenFileDialogSettings() : new SaveFileDialogSettings();
        var first = new Mock<IDialogStorageFile>();
        var other = new Mock<IDialogStorageFile>();
        var next = new FakeView();
        using var accepted = Mock.Of<IDialogStorageFile>();
        Factory.Setup(x => x.ShowDialogAsync(Owner, settings)).Returns(late.Task);
        Factory.Setup(x => x.ShowDialogAsync(next, settings)).ReturnsAsync(accepted);
        var pending = presenter.ShowFrameworkDialogAsync(Factory.Object, Owner, settings, true);
        var queued = presenter.ShowFrameworkDialogAsync(Factory.Object, next, settings, true);

        Owner.Close();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending.WaitAsync(
            TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.False(queued.IsCompleted);
        late.SetResult(multiple ? new[] { first.Object, other.Object } : first.Object);
        Assert.Same(accepted, await queued.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        first.Verify(x => x.Dispose(), Times.Once);
        other.Verify(x => x.Dispose(), multiple ? Times.Once() : Times.Never());
        Mock.Get(accepted).Verify(x => x.Dispose(), Times.Never);
    }

    [Fact]
    public async Task ShowCustomDialogAsync_HostAlreadyClosed_DoesNotStartView()
    {
        var presenter = new NavigationDialogPresenter(Task.CompletedTask, new CancellationToken(canceled: true));
        var view = new FakeView();

        Func<Task> show = () => presenter.ShowCustomDialogAsync(view, Owner);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(show);
        Assert.Null(view.PresentedTo);
    }
}
