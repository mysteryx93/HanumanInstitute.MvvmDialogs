namespace HanumanInstitute.MvvmDialogs.Tests;

public class CloseConfirmationTests
{
    private readonly FakeDialogManager _manager = new();

    [Fact]
    public void Closing_AnotherViewClosesDuringConfirmation_ApprovesBoth()
    {
        var childModel = new ClosingModel();
        var child = new FakeView(childModel);
        var parentModel = new ClosingModel();
        var parent = new FakeView(parentModel);
        var parentArgs = new CancelEventArgs();
        var childArgs = new CancelEventArgs();
        parentModel.Closing = _ => child.RaiseClosing(childArgs);
        using var parentEvents = _manager.RegisterView(parentModel, parent);
        using var childEvents = _manager.RegisterView(childModel, child);

        parent.RaiseClosing(parentArgs);

        Assert.False(parentArgs.Cancel);
        Assert.False(childArgs.Cancel);
        Assert.True(child.ClosingConfirmed);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ConfirmViewClosingAsync_DecisionPending_RejectsOverlapThenAllowsRetry(bool approve)
    {
        var decision = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var model = new ClosingModel { Closing = e => e.Cancel = true, Decision = decision.Task };
        var view = new FakeView(model);
        var pending = _manager.ConfirmViewClosingAsync(view);
        try
        {
            await model.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            var overlap = _manager.ConfirmViewClosingAsync(view);

            Assert.False(await overlap.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        }
        finally
        {
            decision.SetResult(approve);
        }
        Assert.Equal(approve, await pending.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        model.Closing = null;
        Assert.True(await _manager.ConfirmViewClosingAsync(view));
    }

    [Fact]
    public async Task CloseBranchAsync_IntermediateOwnerVetoes_RetryStartsWithRemainingBranch()
    {
        var host = new WindowManager();
        var root = host.Open();
        var model = new ClosingModel { Closing = e => e.Cancel = true, Decision = Task.FromResult(false) };
        var parent = host.Open(root, model);
        var leaf = host.Open(parent);
        var sibling = host.Open(root);

        await host.CloseAsync(root);

        Assert.Equal([leaf], host.Closed);
        model.Closing = null;
        await host.CloseAsync(root);
        Assert.Equal([leaf, parent, sibling, root], host.Closed);
    }

    private class WindowManager : FakeDialogManager
    {
        private readonly Dictionary<IView, List<IView>> _children = [];
        public List<IView> Closed { get; } = [];

        public IView Open(IView? owner = null, FakeDialogModel? model = null)
        {
            var view = new FakeView(model ?? new FakeDialogModel());
            _children.Add(view, []);
            if (owner != null)
            {
                _children[owner].Add(view);
                view.Closed += (_, _) => _children[owner].Remove(view);
            }
            view.Closed += (_, _) => Closed.Add(view);
            return view;
        }

        public Task CloseAsync(IView root) => CloseBranchAsync(root);
        protected override IEnumerable<IView> GetOwnedViews(IView owner) => _children[owner];
    }

    private class ClosingModel : FakeDialogModel, IViewClosing
    {
        public Action<CancelEventArgs>? Closing { get; set; }
        public Task<bool> Decision { get; init; } = Task.FromResult(true);
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void OnClosing(CancelEventArgs e) => Closing?.Invoke(e);

        public async Task OnClosingAsync(CancelEventArgs e)
        {
            Entered.TrySetResult();
            e.Cancel = !await Decision;
        }
    }
}
