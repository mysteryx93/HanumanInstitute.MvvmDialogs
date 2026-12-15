using static HanumanInstitute.MvvmDialogs.Tests.Navigation.FakeNavigationSurface;

namespace HanumanInstitute.MvvmDialogs.Tests.Navigation;

public class NavigationCallbackTests
{
    private readonly FakeNavigationSurface _host = new();
    private NavigationStack<FakePage, object> Stack => _host.Stack;

    [Fact]
    public void Clear_ClosedCallbackShowsPage_LeavesEmptyHost()
    {
        var current = new FakePage(_host);
        var destination = new FakePage(_host);
        Exception? failure = null;
        Stack.Show(current);
        current.Closed += (_, _) => failure = Record.Exception(() => Stack.Show(destination));

        Stack.Clear();

        Assert.IsAssignableFrom<OperationCanceledException>(failure);
        Assert.Empty(Stack.History);
        Assert.Null(_host.CurrentView);
    }

    [Fact]
    public async Task ShowAsync_ClearDuringBinding_DoesNotReopenHost()
    {
        var existing = new FakePage(_host);
        var destination = new FakePage(_host) { Binding = Stack.Clear };
        Stack.Show(existing);

        var show = () => Stack.ShowAsync(destination, null, NavigationAction.Push, CancellationToken.None);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(show);
        Assert.Empty(Stack.History);
        Assert.Null(_host.CurrentView);
    }

    [Fact]
    public void Show_BindingClosesEarlierPage_ReplacesCorrectEntry()
    {
        var first = new FakePage(_host);
        var second = new FakePage(_host);
        var third = new FakePage(_host);
        Stack.Show(first);
        Stack.Show(second);
        Stack.Show(third);
        var replacement = new FakePage(_host, second.ViewModel)
        {
            Binding = first.Close
        };

        Stack.Show(replacement);

        Assert.Equal([third.ViewModel, replacement.ViewModel], Stack.History);
        Assert.Same(replacement, Stack.Current);
    }

    [Fact]
    public async Task ShowAsync_OpenPageBindingClosesIt_LeavesItClosed()
    {
        var first = new FakePage(_host);
        var second = new FakePage(_host);
        Stack.Show(first);
        Stack.Show(second);
        first.Binding = first.Close;

        await Stack.ShowAsync(first, null, NavigationAction.Push, CancellationToken.None);

        Assert.Equal([second.ViewModel], Stack.History);
        Assert.Same(second.Ref, _host.CurrentView);
    }

    [Fact]
    public void Activate_BindingClosesTarget_LeavesItClosed()
    {
        var first = new FakePage(_host);
        var second = new FakePage(_host);
        Stack.Show(first);
        Stack.Show(second);
        first.Binding = first.Close;

        var activated = Stack.Activate(first.ViewModel);

        Assert.False(activated);
        Assert.Equal([second.ViewModel], Stack.History);
        Assert.Same(second.Ref, _host.CurrentView);
    }

    [Fact]
    public void Show_LoadedSubscriberReplacesPage_OnlyLoadsModelOnce()
    {
        var model = new FakeModel();
        var original = new FakePage(_host, model);
        var replacement = new FakePage(_host, model);
        original.Loaded += (_, _) => Stack.Show(replacement);

        Stack.Show(original);

        Assert.Same(replacement, Stack.Current);
        Assert.Equal(1, model.LoadedCount);
    }

    [Fact]
    public async Task GoBackAsync_BindingClosesPreviousPage_RevealsRemainingPage()
    {
        var first = new FakePage(_host);
        var second = new FakePage(_host);
        var third = new FakePage(_host);
        Stack.Show(first);
        Stack.Show(second);
        Stack.Show(third);
        second.Binding = second.Close;

        var closed = await Stack.GoBackAsync();

        Assert.True(closed);
        Assert.Equal([first.ViewModel], Stack.History);
        Assert.Same(first.Ref, _host.CurrentView);
    }

    [Fact]
    public async Task GoBackAsync_BindingClosesOnlyPredecessor_KeepsLastPage()
    {
        var first = new FakePage(_host);
        var second = new FakePage(_host);
        Stack.Show(first);
        Stack.Show(second);
        first.Binding = first.Close;

        var closed = await Stack.GoBackAsync();

        Assert.False(closed);
        Assert.Same(second.ViewModel, Assert.Single(Stack.History));
        Assert.Same(second.Ref, _host.CurrentView);
    }

    [Fact]
    public async Task GoBackAsync_BindingOpensModal_KeepsItsOwner()
    {
        var first = new FakePage(_host);
        var second = new FakePage(_host);
        var modal = new FakePage(_host);
        Stack.Show(first);
        Stack.Show(second);
        first.Binding = () => { _ = Stack.ShowDialogAsync(modal, second); };

        var closed = await Stack.GoBackAsync();

        Assert.False(closed);
        Assert.Equal([first.ViewModel, second.ViewModel, modal.ViewModel], Stack.History);
        Assert.Same(second, modal.Owner);
        Assert.Same(modal.Ref, _host.CurrentView);
    }

    [Fact]
    public void ShowDialogAsync_BindingClosesOwner_RejectsModal()
    {
        var owner = new FakePage(_host);
        var modal = new FakePage(_host)
        {
            Binding = owner.Close
        };
        Stack.Show(owner);

        var present = () => { _ = Stack.ShowDialogAsync(modal, owner); };

        Assert.Throws<InvalidOperationException>(present);
        Assert.Empty(Stack.History);
        Assert.Null(_host.CurrentView);
    }

    [Fact]
    public void ShowDialogAsync_BindingReplacesOwner_UsesOpenOwner()
    {
        var owner = new FakePage(_host);
        var replacement = new FakePage(_host, owner.ViewModel);
        var modal = new FakePage(_host);
        Stack.Show(owner);
        modal.Binding = () => { Stack.Show(replacement); };

        var result = Stack.ShowDialogAsync(modal, owner);

        Assert.False(result.IsCompleted);
        Assert.Same(replacement, modal.Owner);
        Assert.Same(modal.Ref, _host.CurrentView);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Show_LoadClosesAnotherPageThenFails_RestoresHistory(bool closeVisiblePage)
    {
        var first = new FakePage(_host);
        var second = new FakePage(_host);
        var third = new FakePage(_host);
        Stack.Show(first);
        Stack.Show(second);
        Stack.Show(third);
        var replacement = new FakePage(_host, second.ViewModel);
        var pageToClose = closeVisiblePage ? third : first;
        var earlier = closeVisiblePage ? first : second;
        var visible = closeVisiblePage ? second : third;
        var failure = new InvalidOperationException("Loading the replacement failed.");
        replacement.Loaded += (_, _) =>
        {
            pageToClose.Close();
            throw failure;
        };

        var present = () => { Stack.Show(replacement); };

        Assert.Same(failure, Assert.Throws<InvalidOperationException>(present));
        Assert.Equal([earlier.ViewModel, visible.ViewModel], Stack.History);
        Assert.Same(visible.Ref, _host.CurrentView);
        Assert.True(Stack.CanPop);
    }

    [Fact]
    public void Show_LoadOpensModalThenFails_CancelsModal()
    {
        var previous = new FakePage(_host);
        var owner = new FakePage(_host);
        var modal = new FakePage(_host);
        var failure = new InvalidOperationException("Loading the owner failed.");
        Stack.Show(previous);
        Task? modalResult = null;
        owner.Loaded += (_, _) =>
        {
            modalResult = Stack.ShowDialogAsync(modal, owner);
            throw failure;
        };

        var present = () => { Stack.Show(owner); };

        Assert.Same(failure, Assert.Throws<InvalidOperationException>(present));
        Assert.True(modalResult!.IsCanceled);
        Assert.Equal([previous.ViewModel], Stack.History);
        Assert.Same(previous.Ref, _host.CurrentView);
    }
}