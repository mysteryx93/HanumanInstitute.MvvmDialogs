using static HanumanInstitute.MvvmDialogs.Tests.Navigation.FakeNavigationSurface;

namespace HanumanInstitute.MvvmDialogs.Tests.Navigation;

public class NavigationStackTests
{
    private readonly FakeNavigationSurface _host = new();
    private NavigationStack<FakePage, object> Stack => _host.Stack;

    [Fact]
    public async Task HistoryChanged_ShowAndClose_RaisedAfterEachChange()
    {
        var first = new FakePage(_host);
        var second = new FakePage(_host);
        var counts = new List<int>();
        Stack.HistoryChanged += (_, _) => counts.Add(Stack.History.Count);

        Stack.Show(first);
        Stack.Show(second);
        await Stack.GoBackAsync();

        Assert.Equal([1, 2, 1], counts);
    }

    [Fact]
    public async Task ShowAsync_ResetToModalOwner_CancelsModalAndKeepsOnlyDestination()
    {
        var owner = new FakePage(_host);
        var modal = new FakePage(_host);
        var destination = new FakePage(_host, owner.ViewModel);
        Stack.Show(new FakePage(_host));
        Stack.Show(owner);
        var result = Stack.ShowDialogAsync(modal, owner);

        await Stack.ShowAsync(destination, modal, NavigationAction.Reset, CancellationToken.None);

        Assert.Same(destination, Stack.Current);
        Assert.Same(destination.ViewModel, Assert.Single(Stack.History));
        Assert.False(Stack.CanPop);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => result);
    }

    [Fact]
    public async Task ShowAsync_ResetDestinationFailsToLoad_PreservesHistoryAndModalOwner()
    {
        var owner = new FakePage(_host);
        var modal = new FakePage(_host);
        var destination = new FakePage(_host, owner.ViewModel);
        destination.Loaded += (_, _) => throw new InvalidOperationException("Cannot load the destination.");
        Stack.Show(owner);
        var result = Stack.ShowDialogAsync(modal, owner);

        var show = () => Stack.ShowAsync(destination, modal, NavigationAction.Reset, CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(show);
        Assert.Equal([owner.ViewModel, modal.ViewModel], Stack.History);
        Assert.Same(owner, modal.Owner);
        Assert.Same(modal, Stack.Current);
        Assert.False(result.IsCompleted);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ShowDialogAsync_AlreadyOpenModel_PreservesFirstResult(bool newPage)
    {
        var owner = new FakePage(_host);
        var modal = new FakePage(_host);
        Stack.Show(owner);
        var first = Stack.ShowDialogAsync(modal, owner);

        var duplicate = newPage ? new FakePage(_host, modal.ViewModel) : modal;
        Action act = () => { _ = Stack.ShowDialogAsync(duplicate, owner); };

        Assert.Throws<InvalidOperationException>(act);
        Assert.Equal([owner.ViewModel, modal.ViewModel], Stack.History);
        Assert.False(first.IsCompleted);
        Stack.Clear();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
    }

    [Fact]
    public async Task Show_OpenModalPage_PreservesPendingResult()
    {
        var owner = new FakePage(_host);
        var modal = new FakePage(_host);
        Stack.Show(owner);
        var result = Stack.ShowDialogAsync(modal, owner);

        var act = () => Stack.Show(modal);

        Assert.Throws<InvalidOperationException>(act);
        Assert.Equal([owner.ViewModel, modal.ViewModel], Stack.History);
        Stack.Clear();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => result);
    }

    [Fact]
    public async Task ShowDialogAsync_ClosedPageOwner_Throws()
    {
        var owner = new FakePage(_host);
        var modal = new FakePage(_host);
        Stack.Show(owner);
        await Stack.RequestCloseAsync(owner);

        Action act = () => { _ = Stack.ShowDialogAsync(modal, owner); };

        Assert.Throws<InvalidOperationException>(act);
        Assert.Empty(Stack.History);
    }

    [Fact]
    public async Task GoBackAsync_WithLogger_LogsShownDeclinedAndClosedPages()
    {
        var logger = new FakeLogger<object>();
        Stack.Logger = logger;
        var first = new FakePage(_host);
        var second = new FakePage(_host, new FakeEditor()) { CloseDecision = Task.FromResult(false) };
        Stack.Show(first);
        Stack.Show(second);

        var declined = await Stack.GoBackAsync();
        second.CloseDecision = Task.FromResult(true);
        var closed = await Stack.GoBackAsync();

        Assert.False(declined);
        Assert.True(closed);
        Assert.Equal([1, 2], logger.WithEvent(20).Select(x => (int)x.Values["Count"]!));
        Assert.Equal(typeof(FakeEditor), Assert.Single(logger.WithEvent(26)).Values["ViewModelType"]);
        var pagesClosed = Assert.Single(logger.WithEvent(25));
        Assert.Equal(nameof(FakeEditor), pagesClosed.Values["ClosedTypes"]);
        Assert.Equal(typeof(FakeModel), pagesClosed.Values["CurrentType"]);
    }

    [Fact]
    public async Task History_PushAndBack_RaisesCollectionChangedForBoundLists()
    {
        var first = new FakeModel();
        var second = new FakeModel();
        var changes = new List<object[]>();
        var history = Assert.IsAssignableFrom<System.Collections.Specialized.INotifyCollectionChanged>(Stack.History);
        history.CollectionChanged += (_, e) =>
        {
            Assert.Equal(System.Collections.Specialized.NotifyCollectionChangedAction.Reset, e.Action);
            changes.Add(((System.Collections.IList)Stack.History).Cast<object>().ToArray());
        };

        Stack.Show(new FakePage(_host, first));
        Stack.Show(new FakePage(_host, second));
        await Stack.GoBackAsync();

        Assert.Equal([[first], [first, second], [first]], changes);
        Assert.Throws<NotSupportedException>(() => ((System.Collections.IList)Stack.History).Add(second));
    }

    [Fact]
    public async Task GoBackAsync_OnlyPage_LogsNothingToClose()
    {
        var logger = new FakeLogger<object>();
        Stack.Logger = logger;
        Stack.Show(new FakePage(_host));

        var closed = await Stack.GoBackAsync();

        Assert.False(closed);
        Assert.Equal(1, (int)Assert.Single(logger.WithEvent(30)).Values["Count"]!);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Show_CurrentPageWithReplace_KeepsPage(bool asynchronous)
    {
        var page = new FakePage(_host);
        Stack.Show(page);
        var options = NavigationAction.Replace;

        if (asynchronous)
        {
            await Stack.ShowAsync(page, null, options, CancellationToken.None);
        }
        else
        {
            Stack.Show(page, options);
        }

        Assert.Same(page, Stack.Current);
        Assert.Same(page.ViewModel, Assert.Single(Stack.History));
        Assert.Same(page.Ref, _host.CurrentView);
    }

    [Fact]
    public async Task RequestCloseAsync_VetoThenActivate_KeepsModelLoaded()
    {
        var model = new FakeModel();
        var page = new FakePage(_host, model)
        {
            CloseDecision = Task.FromResult(false)
        };
        Stack.Show(page);
        Stack.Show(new FakePage(_host));

        Assert.False(await Stack.RequestCloseAsync(page));
        Assert.True(Stack.Activate(model));
        Assert.Equal(1, model.LoadedCount);
        Assert.Equal(0, model.ClosedCount);
    }

    [Fact]
    public async Task GoBackAsync_CalledTwiceDuringConfirmation_WaitsForOneDecision()
    {
        var approval = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var confirmations = 0;
        var first = new FakePage(_host);
        var second = new FakePage(_host)
        {
            Confirm = () =>
            {
                confirmations++;
                return approval.Task;
            }
        };
        Stack.Show(first);
        Stack.Show(second);

        var back1 = Stack.GoBackAsync();
        var back2 = Stack.GoBackAsync();
        var waitingForApproval = !back1.IsCompleted && !back2.IsCompleted;
        approval.SetResult(true);
        var results = await Task.WhenAll(back1, back2).WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);

        Assert.True(waitingForApproval);
        Assert.All(results, Assert.True);
        Assert.Equal(1, confirmations);
        Assert.Same(first.ViewModel, Assert.Single(Stack.History));
    }

    [Fact]
    public async Task GoBackAsync_ReenteredFromConfirmation_SharesDecision()
    {
        Task<bool>? nested = null;
        var confirmations = 0;
        var first = new FakePage(_host);
        var second = new FakePage(_host)
        {
            Confirm = () =>
            {
                if (++confirmations == 1)
                {
                    nested = Stack.GoBackAsync();
                }
                return Task.FromResult(true);
            }
        };
        Stack.Show(first);
        Stack.Show(second);

        var result = await Stack.GoBackAsync();

        Assert.True(result);
        Assert.True(await nested!);
        Assert.Equal(1, confirmations);
        Assert.Same(first.ViewModel, Assert.Single(Stack.History));
    }

    [Fact]
    public async Task GoBackAsync_PredecessorClosesDuringConfirmation_KeepsLastPage()
    {
        var approval = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = new FakePage(_host);
        var second = new FakePage(_host)
        {
            CloseDecision = approval.Task
        };
        Stack.Show(first);
        Stack.Show(second);

        var back = Stack.GoBackAsync();
        var wasPending = !back.IsCompleted;
        await Stack.RequestCloseAsync(first);
        approval.SetResult(true);

        Assert.True(wasPending);
        Assert.False(await back);
        Assert.False(Stack.CanPop);
        Assert.Same(second.ViewModel, Assert.Single(Stack.History));
    }

    [Fact]
    public async Task RequestCloseAsync_AsyncApproval_RaisesClosed()
    {
        var root = new FakePage(_host);
        var model = new FakeEditor { Approve = true };
        var child = new FakePage(_host, model);
        Stack.Show(root);
        var dialog = Stack.ShowDialogAsync(child, root);

        var closed = await Stack.RequestCloseAsync(child);

        Assert.True(closed);
        Assert.True(dialog.IsCompletedSuccessfully);
        Assert.Equal(1, model.ClosingRaised);
        Assert.Equal(1, model.ClosingAsyncRaised);
        Assert.Equal(1, model.ClosedCount);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GoBackAsync_ModalReturnsPastEditor_HonorsConfirmation(bool approve)
    {
        var root = new FakePage(_host);
        var editorModel = new FakeEditor { Approve = approve };
        var editor = new FakePage(_host, editorModel);
        var modal = new FakePage(_host);
        Stack.Show(root);
        Stack.Show(editor);
        var pending = Stack.ShowDialogAsync(modal, root);

        var closed = await Stack.GoBackAsync();

        Assert.Equal(approve, closed);
        Assert.Equal(1, editorModel.ClosingAsyncRaised);
        Assert.Equal(approve ? 1 : 0, editorModel.ClosedCount);
        Assert.Same(approve ? root : modal, Stack.Current);
        Assert.Equal(approve ? 1 : 3, Stack.History.Count);
        Assert.Equal(approve, pending.IsCompleted);
    }
}