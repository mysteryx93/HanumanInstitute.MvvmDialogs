namespace HanumanInstitute.MvvmDialogs.Tests.Navigation;

public class NavigationSlotsTests
{
    private readonly FakeSlots _slots = new() { PageTransition = "fade" };
    private readonly object _first = new();
    private readonly object _second = new();

    [Fact]
    public void Display_View_ShowsItInActiveSlot()
    {
        var slots = new FakeSlots();

        _slots.Display(_first);

        Assert.Same(_first, _slots.ActiveSlot.Content);
        Assert.Null(_slots.InactiveSlot.Content);
    }

    [Fact]
    public async Task TransitionAsync_NotLaidOut_CommitsWithoutAnimation()
    {
        _slots.Ready = false;
        _slots.Display(_first);

        await _slots.TransitionAsync(new(ShowSecond, isForward: true, () => null), TestContext.Current.CancellationToken);

        Assert.Same(_second, _slots.ActiveSlot.Content);
        Assert.Null(_slots.InactiveSlot.Content);
        Assert.Empty(_slots.Animations);
    }

    [Fact]
    public async Task TransitionAsync_WithTransition_ShowsBothPagesThenEmptiesOutgoing()
    {
        _slots.Display(_first);
        var animation = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _slots.Animation = animation.Task;

        var transition = _slots.TransitionAsync(new(ShowSecond, isForward: true, () => null), TestContext.Current.CancellationToken);

        var (played, outgoing, incoming, forward) = Assert.Single(_slots.Animations);
        var duringAnimation = (outgoing.Content, incoming.Content);
        animation.SetResult();
        await transition;

        Assert.Equal("fade", played);
        Assert.Equal((_first, _second), duringAnimation);
        Assert.True(forward);
        Assert.Same(_second, _slots.ActiveSlot.Content);
        Assert.Null(_slots.InactiveSlot.Content);
    }

    [Fact]
    public async Task TransitionAsync_DeclaredTransition_TakesPrecedence()
    {
        _slots.Display(_first);

        await _slots.TransitionAsync(new(ShowSecond, isForward: false, () => "slide"), TestContext.Current.CancellationToken);

        var (played, _, _, forward) = Assert.Single(_slots.Animations);
        Assert.Equal("slide", played);
        Assert.False(forward);
    }

    [Fact]
    public async Task TransitionAsync_ImmediateTransition_SkipsAnimation()
    {
        _slots.PageTransition = FakeSlots.Immediate;
        _slots.Display(_first);

        await _slots.TransitionAsync(new(ShowSecond, isForward: true, () => null), TestContext.Current.CancellationToken);

        Assert.Empty(_slots.Animations);
        Assert.Same(_second, _slots.ActiveSlot.Content);
        Assert.Null(_slots.InactiveSlot.Content);
    }

    [Fact]
    public async Task TransitionAsync_CommitWithoutDisplay_KeepsCurrentPage()
    {
        _slots.Display(_first);

        await _slots.TransitionAsync(new(() => false, isForward: true, () => null), TestContext.Current.CancellationToken);

        Assert.Empty(_slots.Animations);
        Assert.Same(_first, _slots.ActiveSlot.Content);
        Assert.Null(_slots.InactiveSlot.Content);
    }

    [Fact]
    public async Task TransitionAsync_CommitThrows_KeepsCurrentPage()
    {
        _slots.Display(_first);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _slots.TransitionAsync(new(() => throw new InvalidOperationException(), isForward: true, () => null), TestContext.Current.CancellationToken));

        Assert.Same(_first, _slots.ActiveSlot.Content);
        Assert.Null(_slots.InactiveSlot.Content);
    }

    [Fact]
    public async Task TransitionAsync_AnimationLookupThrows_EmptiesOutgoing()
    {
        _slots.Display(_first);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _slots.TransitionAsync(new(ShowSecond, isForward: true, () => throw new InvalidOperationException()), TestContext.Current.CancellationToken));

        Assert.Same(_second, _slots.ActiveSlot.Content);
        Assert.Null(_slots.InactiveSlot.Content);
    }

    [Fact]
    public async Task Display_OutgoingViewDuringAnimation_BecomesActiveAgain()
    {
        _slots.Display(_first);
        var animation = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _slots.Animation = animation.Task;
        var transition = _slots.TransitionAsync(new(ShowSecond, isForward: true, () => null), TestContext.Current.CancellationToken);

        _slots.Display(_first);
        animation.SetResult();
        await transition;

        Assert.Same(_first, _slots.ActiveSlot.Content);
        Assert.Null(_slots.InactiveSlot.Content);
    }

    [Fact]
    public async Task TransitionAsync_AnimationCanceled_EmptiesOutgoing()
    {
        _slots.Display(_first);
        var animation = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _slots.Animation = animation.Task;
        var transition = _slots.TransitionAsync(new(ShowSecond, isForward: true, () => null), TestContext.Current.CancellationToken);

        animation.SetCanceled(TestContext.Current.CancellationToken);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => transition);
        Assert.Same(_second, _slots.ActiveSlot.Content);
        Assert.Null(_slots.InactiveSlot.Content);
    }

    // Shows the destination at the handoff, as the navigation surface does.
    private bool ShowSecond()
    {
        _slots.Display(_second);
        return true;
    }
}
