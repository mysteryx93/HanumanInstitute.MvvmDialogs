using static HanumanInstitute.MvvmDialogs.Tests.Navigation.FakeNavigationSurface;

namespace HanumanInstitute.MvvmDialogs.Tests.Navigation;

public class NavigationBackTests
{
    private readonly RecordingSurface _host = new();
    private NavigationStack<FakePage, object> Stack => _host.Stack;

    [Fact]
    public async Task RequestCloseAsync_FirstStepOfModalChain_PlaysOneReverseTransitionToLauncher()
    {
        var launcher = new FakePage(_host);
        var step1 = new FakePage(_host);
        var step2 = new FakePage(_host);
        var step3 = new FakePage(_host);
        // The first step's view is released while covered; its transition outlives it.
        step1.DeclaredViewCacheMode = NavigationViewCacheMode.NoCache;
        step1.DeclaredTransition = "Anim1";
        step2.DeclaredTransition = "Anim2";
        step3.DeclaredTransition = "Anim3";
        Stack.Show(launcher);
        var result1 = Stack.ShowDialogAsync(step1, launcher);
        var result2 = Stack.ShowDialogAsync(step2, step1);
        _ = Stack.ShowDialogAsync(step3, step2);

        var closed = await Stack.RequestCloseAsync(step1);

        Assert.True(closed);
        Assert.Equal([true, true, true, false], _host.Steps);
        Assert.Equal(["Anim1", "Anim2", "Anim3", "Anim1"], _host.Transitions);
        Assert.Same(launcher, Stack.Current);
        Assert.Same(launcher.Ref, _host.CurrentView);
        await result1;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => result2);
    }

    [Fact]
    public async Task RequestCloseAsync_MiddleStepOfModalChain_PlaysOneReverseTransitionToItsOwner()
    {
        var launcher = new FakePage(_host);
        var step1 = new FakePage(_host);
        var step2 = new FakePage(_host);
        var step3 = new FakePage(_host);
        step2.DeclaredTransition = "Anim2";
        step3.DeclaredTransition = "Anim3";
        Stack.Show(launcher);
        _ = Stack.ShowDialogAsync(step1, launcher);
        _ = Stack.ShowDialogAsync(step2, step1);
        _ = Stack.ShowDialogAsync(step3, step2);

        var closed = await Stack.RequestCloseAsync(step2);

        Assert.True(closed);
        Assert.Equal([true, true, true, false], _host.Steps);
        Assert.Equal([null, "Anim2", "Anim3", "Anim2"], _host.Transitions);
        Assert.Equal([launcher.ViewModel, step1.ViewModel], Stack.History);
        Assert.Same(step1.Ref, _host.CurrentView);
    }

    [Fact]
    public async Task RequestCloseAsync_CurrentModelessPage_PlaysReverseTransition()
    {
        var first = new FakePage(_host);
        var second = new FakePage(_host);
        Stack.Show(first);
        Stack.Show(second);

        var closed = await Stack.RequestCloseAsync(second);

        Assert.True(closed);
        Assert.Equal([false], _host.Steps);
        Assert.Same(first, Stack.Current);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Close_HostClearedDuringConfirmation_DoesNotAskRetiredPages(bool backToTarget)
    {
        var menu = new FakePage(_host);
        var editor = new FakeEditor { Approve = true };
        var page = new FakePage(_host, editor);
        var decision = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var prompt = new FakePage(_host) { CloseDecision = decision.Task };
        Stack.Show(menu);
        Stack.Show(page);
        var modal = Stack.ShowDialogAsync(prompt, page);
        var pending = backToTarget ? Stack.GoBackAsync(menu.ViewModel) : Stack.RequestCloseAsync(page);
        Assert.True(prompt.IsConfirming);

        Stack.Clear();
        decision.SetResult(true);

        Assert.False(await pending);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => modal);
        Assert.Equal(1, editor.ClosedCount);
        Assert.Equal(0, editor.ClosingRaised);
        Assert.Empty(Stack.History);
    }

    [Fact]
    public async Task GoBackAsync_TargetBelowPages_ClosesThemWithOneReverseTransition()
    {
        var menu = new FakePage(_host);
        var level = new FakePage(_host) { DeclaredTransition = "Level" };
        var options = new FakePage(_host) { DeclaredTransition = "Options" };
        Stack.Show(menu);
        Stack.Show(level);
        Stack.Show(options);

        var returned = await Stack.GoBackAsync(menu.ViewModel);

        Assert.True(returned);
        Assert.Equal([menu.ViewModel], Stack.History);
        Assert.Same(menu.Ref, _host.CurrentView);
        Assert.Equal([false], _host.Steps);
        Assert.Equal(["Level"], _host.Transitions);
    }

    [Fact]
    public async Task GoBackAsync_TargetClosesDuringBinding_KeepsCurrentPage()
    {
        var first = new FakePage(_host);
        var target = new FakePage(_host) { DeclaredViewCacheMode = NavigationViewCacheMode.NoCache };
        var current = new FakePage(_host);
        Stack.Show(first);
        Stack.Show(target);
        Stack.Show(current);
        target.Binding = target.Close;

        var returned = await Stack.GoBackAsync(target.ViewModel);

        Assert.False(returned);
        Assert.Equal([first.ViewModel, current.ViewModel], Stack.History);
        Assert.Same(current.Ref, _host.CurrentView);
    }

    [Fact]
    public async Task GoBackAsync_PageAboveTargetVetoes_KeepsHistory()
    {
        var menu = new FakePage(_host);
        var editor = new FakePage(_host) { CloseDecision = Task.FromResult(false) };
        var options = new FakePage(_host);
        Stack.Show(menu);
        Stack.Show(editor);
        Stack.Show(options);

        var returned = await Stack.GoBackAsync(menu.ViewModel);

        Assert.False(returned);
        Assert.Equal([menu.ViewModel, editor.ViewModel, options.ViewModel], Stack.History);
        Assert.Empty(_host.Steps);
    }

    [Fact]
    public async Task GoBackAsync_TargetIsCurrent_ReturnsFalse()
    {
        var menu = new FakePage(_host);
        Stack.Show(menu);

        Assert.False(await Stack.GoBackAsync(menu.ViewModel));
        Assert.False(await Stack.GoBackAsync(new FakeEditor()));
    }

    [Fact]
    public async Task GoBackAsync_ModalChainAboveTarget_CompletesFirstStepAndCancelsTheRest()
    {
        var launcher = new FakePage(_host);
        var step1 = new FakePage(_host);
        var step2 = new FakePage(_host);
        Stack.Show(launcher);
        var result1 = Stack.ShowDialogAsync(step1, launcher);
        var result2 = Stack.ShowDialogAsync(step2, step1);

        var returned = await Stack.GoBackAsync(launcher.ViewModel);

        Assert.True(returned);
        Assert.Same(launcher, Stack.Current);
        await result1;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => result2);
    }

    [Fact]
    public async Task ShowAsync_OwnerBehindModal_ReportsPageNotCurrent()
    {
        var owner = new FakePage(_host);
        var modal = new FakePage(_host);
        var replacement = new FakePage(_host, owner.ViewModel);
        Stack.Show(owner);
        _ = Stack.ShowDialogAsync(modal, owner);

        await Stack.ShowAsync(replacement, null, NavigationAction.Push, CancellationToken.None);

        Assert.False(_host.Result);
        Assert.True(_host.Steps.Last());
        Assert.Same(modal, Stack.Current);
    }

    [Fact]
    public async Task ShowAsync_LoadCallback_JoinsTheRunningTransition()
    {
        var first = new FakePage(_host);
        var second = new FakePage(_host);
        Task? nested = null;
        first.Loaded += (_, _) => nested = Stack.ShowAsync(second, null, NavigationAction.Push, CancellationToken.None);
        var nestedBeforeHandoffEnded = false;
        first.Loaded += (_, _) => nestedBeforeHandoffEnded = nested!.IsCompleted;

        await Stack.ShowAsync(first, null, NavigationAction.Push, CancellationToken.None);
        await nested!;

        Assert.False(nestedBeforeHandoffEnded);
        Assert.Equal([true], _host.Steps);
        Assert.Same(second, Stack.Current);
        Assert.Equal([first.ViewModel, second.ViewModel], Stack.History);
    }

    // Commits at once and records the direction of each transition.
    private class RecordingSurface : FakeNavigationSurface, INavigationTransition
    {
        public bool Result { get; private set; }
        public List<bool> Steps { get; } = [];
        public List<object?> Transitions { get; } = [];

        public Task TransitionAsync(NavigationTransitionContext context, CancellationToken cancellationToken)
        {
            Steps.Add(context.IsForward);
            Result = context.SwitchPage();
            Transitions.Add(context.PageAnimation);
            return Task.CompletedTask;
        }
    }
}
