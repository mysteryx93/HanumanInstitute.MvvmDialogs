namespace HanumanInstitute.MvvmDialogs.Tests;

public class DialogServiceTests
{
    private readonly Mock<IDialogManager> _manager = new();
    private readonly FakeDialogModel _owner = new();
    private readonly FakeDialogModel _child = new();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [InlineData(null)]
    public async Task ShowDialogAsync_AfterClose_ReadsTheFinalModelResult(bool? result)
    {
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _manager.Setup(x => x.ShowDialogAsync(_owner, _child)).Returns(closed.Task);
        var service = new FakeDialogService(_manager.Object);
        _child.DialogResult = result != true;

        var pending = service.ShowDialogAsync(_owner, _child);
        var returnedEarly = pending.IsCompleted;
        _child.DialogResult = result;
        closed.SetResult();

        Assert.False(returnedEarly);
        Assert.Equal(result, await pending.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ShowDialogAsync_OwnerClosed_PropagatesCancellation()
    {
        _manager.Setup(x => x.ShowDialogAsync(_owner, _child)).Returns(Task.FromCanceled(new CancellationToken(true)));
        var service = new FakeDialogService(_manager.Object);

        var show = () => service.ShowDialogAsync(_owner, _child);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(show);
    }

    [Fact]
    public async Task ShowMessageBoxAsync_UserChoosesNo_DistinguishesRefusalFromCancel()
    {
        var service = new FakeDialogService(_manager.Object);
        _manager.Setup(x => x.ShowFrameworkDialogAsync(_owner, It.Is<MessageBoxSettings>(s =>
            s.Content == "Save changes?" && s.Button == MessageBoxButton.YesNoCancel && s.DefaultValue == false)))
            .ReturnsAsync(false);

        var result = await service.ShowMessageBoxAsync(_owner, "Save changes?",
            button: MessageBoxButton.YesNoCancel, defaultResult: false);

        Assert.False(result);
    }

    [Fact]
    public void CreateViewModel_TransientFactory_ResolvesEachRequest()
    {
        var models = new Queue<FakeDialogModel>([_owner, _child]);
        var service = new FakeDialogService(_manager.Object, type => type == typeof(FakeDialogModel) ? models.Dequeue() : null);

        var first = service.CreateViewModel<FakeDialogModel>();
        var second = service.CreateViewModel<FakeDialogModel>();

        Assert.Same(_owner, first);
        Assert.Same(_child, second);
    }

    [Fact]
    public void CreateViewModel_UnresolvedType_RejectsMissingModel()
    {
        var service = new FakeDialogService(_manager.Object, _ => null);

        var create = () => service.CreateViewModel<FakeDialogModel>();

        Assert.Throws<InvalidOperationException>(create);
    }
}
