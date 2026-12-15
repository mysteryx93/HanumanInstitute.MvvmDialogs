using static HanumanInstitute.MvvmDialogs.Tests.Navigation.FakeNavigationSurface;

namespace HanumanInstitute.MvvmDialogs.Tests.Navigation;

public class NavigationTransitionTests
{
    [Fact]
    public async Task ShowAsync_TransitionStartedHandlerThrows_AllowsNextShow()
    {
        var surface = new FakeTransitionSurface();
        var first = new FakePage(surface);
        var second = new FakePage(surface);
        surface.Stack.Show(first);
        surface.Stack.TransitionChanged += ThrowAtStart;

        var failure = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            surface.Stack.ShowAsync(second, null, NavigationAction.Push, TestContext.Current.CancellationToken));
        surface.Stack.TransitionChanged -= ThrowAtStart;

        Assert.Equal("Transition observer failed.", failure.Message);
        Assert.False(surface.Stack.IsTransitioning);
        Assert.Same(first, surface.Stack.Current);
        var next = surface.Stack.ShowAsync(second, null, NavigationAction.Push, TestContext.Current.CancellationToken);
        await surface.WaitForStartAsync();
        surface.Release();
        await next;
        Assert.Same(second, surface.Stack.Current);

        void ThrowAtStart(object? sender, EventArgs args)
        {
            if (surface.Stack.IsTransitioning)
            {
                throw new InvalidOperationException("Transition observer failed.");
            }
        }
    }

    [Fact]
    public async Task ShowAsync_ResetCanceledBeforeHandoff_PreservesHistory()
    {
        var surface = new FakeTransitionSurface();
        var first = new FakePage(surface);
        var second = new FakePage(surface);
        var destination = new FakePage(surface);
        surface.Stack.Show(first);
        surface.Stack.Show(second);
        using var cancellation = new CancellationTokenSource();
        var options = NavigationAction.Reset;
        var show = surface.Stack.ShowAsync(destination, second, options, cancellation.Token);

        cancellation.Cancel();
        surface.Release();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => show);
        Assert.Equal([first.ViewModel, second.ViewModel], surface.Stack.History);
        Assert.Same(second, surface.Stack.Current);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ShowDialogAsync_WithTransition_SlidesInAndOut(bool back)
    {
        var surface = new FakeTransitionSurface();
        var owner = new FakePage(surface);
        var modal = new FakePage(surface);
        surface.Stack.Show(owner);

        var result = surface.Stack.ShowDialogAsync(modal, owner);
        var opening = (surface.Forward, surface.Stack.Current);
        surface.Release();
        var close = back ? surface.Stack.GoBackAsync() : surface.Stack.RequestCloseAsync(modal);
        var closing = (surface.Forward, surface.Stack.Current, result.IsCompleted);
        surface.Release();

        Assert.Equal((true, owner), opening);
        Assert.Equal((false, modal, false), closing);
        Assert.True(await close);
        await result;
        Assert.Same(owner, surface.Stack.Current);
    }

    [Fact]
    public void ShowDialogAsync_SelfPresentedModal_RegistersBeforeNativeShow()
    {
        var surface = new FakeTransitionSurface();
        var owner = new FakePage(surface);
        var popup = new SelfPresentedPage(surface);
        surface.Stack.Show(owner);

        var result = surface.Stack.ShowDialogAsync(popup, owner);

        Assert.Same(popup, surface.Stack.Current);
        Assert.False(result.IsCompleted);
    }

    [Fact]
    public async Task RequestCloseAsync_SelfPresentedModal_CompletesWithoutPageTransition()
    {
        var surface = new FakeTransitionSurface();
        var owner = new FakePage(surface);
        var popup = new SelfPresentedPage(surface);
        surface.Stack.Show(owner);
        var result = surface.Stack.ShowDialogAsync(popup, owner);

        var close = surface.Stack.RequestCloseAsync(popup);

        Assert.True(close.IsCompletedSuccessfully);
        Assert.True(await close);
        Assert.True(result.IsCompletedSuccessfully);
        Assert.Same(owner, surface.Stack.Current);
    }

    [Fact]
    public async Task ShowAsync_DuringTransition_WaitsForTheRunningChange()
    {
        var surface = new FakeTransitionSurface();
        var first = new FakePage(surface);
        var second = new FakePage(surface);
        var third = new FakePage(surface);
        surface.Stack.Show(first);
        var running = surface.Stack.ShowAsync(second, null, NavigationAction.Push, CancellationToken.None);

        var queued = surface.Stack.ShowAsync(third, null, NavigationAction.Push, CancellationToken.None);
        var queuedBeforeRelease = queued.IsCompleted;
        surface.Release();
        await running;
        await surface.WaitForStartAsync();
        surface.Release();
        await queued;

        Assert.False(queuedBeforeRelease);
        Assert.Equal([first.ViewModel, second.ViewModel, third.ViewModel], surface.Stack.History);
    }

    [Fact]
    public async Task ShowAsync_QueuedReplace_RemovesItsSource()
    {
        var surface = new FakeTransitionSurface();
        var login = new FakePage(surface);
        var notice = new FakePage(surface);
        var account = new FakePage(surface);
        surface.Stack.Show(login);
        var running = surface.Stack.ShowAsync(notice, null, NavigationAction.Push, CancellationToken.None);
        var queued = surface.Stack.ShowAsync(account, login, NavigationAction.Replace, CancellationToken.None);

        surface.Release();
        await running;
        await surface.WaitForStartAsync();
        surface.Release();
        await queued;

        Assert.Equal([notice.ViewModel, account.ViewModel], surface.Stack.History);
    }

    [Fact]
    public async Task ShowAsync_SourceClosesWhileQueued_CancelsRequest()
    {
        var surface = new FakeTransitionSurface();
        var first = new FakePage(surface);
        var second = new FakePage(surface);
        var third = new FakePage(surface);
        surface.Stack.Show(first);
        var running = surface.Stack.ShowAsync(second, null, NavigationAction.Replace, CancellationToken.None);
        var queued = surface.Stack.ShowAsync(third, first, NavigationAction.Push, CancellationToken.None);

        surface.Release();
        await running;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => queued);
        Assert.Same(second.ViewModel, Assert.Single(surface.Stack.History));
    }

    [Fact]
    public async Task ShowDialogAsync_SelfPresentedModalDuringTransition_RegistersAfterIt()
    {
        var surface = new FakeTransitionSurface();
        var owner = new FakePage(surface);
        var second = new FakePage(surface);
        var popup = new SelfPresentedPage(surface);
        surface.Stack.Show(owner);
        var running = surface.Stack.ShowAsync(second, null, NavigationAction.Push, CancellationToken.None);
        var loaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        popup.Loaded += (_, _) => loaded.TrySetResult();

        var result = surface.Stack.ShowDialogAsync(popup, owner);
        var openBeforeRelease = surface.Stack.IsOpen(popup);
        surface.Release();
        await running;
        await loaded.Task.WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);

        Assert.False(openBeforeRelease);
        Assert.Same(popup, surface.Stack.Current);
        Assert.False(result.IsCompleted);
    }

    [Fact]
    public async Task WaitForTransitionAsync_HostClears_CancelsWait()
    {
        var surface = new FakeTransitionSurface();
        var first = new FakePage(surface);
        var second = new FakePage(surface);
        surface.Stack.Show(first);
        var running = surface.Stack.ShowAsync(second, null, NavigationAction.Push, CancellationToken.None);
        var queued = surface.Stack.ShowAsync(new FakePage(surface), null, NavigationAction.Push, CancellationToken.None);

        surface.Stack.Clear();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => queued);
        surface.Release();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => running);
        Assert.Empty(surface.Stack.History);
    }

    [Fact]
    public async Task ShowDialogAsync_OwnerClosesDuringTransition_DoesNotOpenModal()
    {
        var surface = new FakeTransitionSurface();
        var owner = new FakePage(surface);
        var modal = new FakePage(surface);
        surface.Stack.Show(owner);
        var result = surface.Stack.ShowDialogAsync(modal, owner);

        await surface.Stack.RequestCloseAsync(owner);
        surface.Release();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => result);
        Assert.Empty(surface.Stack.History);
    }

    [Fact]
    public async Task GoBackAsync_WithTransition_WaitsForBackwardHandoff()
    {
        var surface = new FakeTransitionSurface();
        var first = new FakePage(surface);
        var second = new FakePage(surface);
        surface.Stack.Show(first);
        surface.Stack.Show(second);

        var pending = surface.Stack.GoBackAsync();
        var currentBeforeHandoff = surface.Stack.Current;
        surface.Release();

        Assert.False(surface.Forward);
        Assert.Same(second, currentBeforeHandoff);
        Assert.True(await pending);
        Assert.Same(first, surface.Stack.Current);
    }

    [Fact]
    public async Task GoBackAsync_HostClearsDuringTransition_LeavesHostEmpty()
    {
        var surface = new FakeTransitionSurface();
        surface.Stack.Show(new FakePage(surface));
        surface.Stack.Show(new FakePage(surface));
        var pending = surface.Stack.GoBackAsync();

        surface.Stack.Clear();
        surface.Release();

        Assert.False(await pending);
        Assert.True(surface.Token.IsCancellationRequested);
        Assert.Empty(surface.Stack.History);
    }

    [Fact]
    public async Task Activate_DuringTransition_StartsAfterIt()
    {
        var surface = new FakeTransitionSurface();
        var logger = new FakeLogger<object>();
        surface.Stack.Logger = logger;
        var first = new FakePage(surface);
        var second = new FakePage(surface);
        var third = new FakePage(surface);
        surface.Stack.Show(first);
        surface.Stack.Show(second);
        var show = surface.Stack.ShowAsync(third, null, NavigationAction.Push, CancellationToken.None);

        var activated = surface.Stack.Activate(first.ViewModel);
        surface.Release();
        await show;
        await surface.WaitForStartAsync();
        surface.Release();
        await surface.Stack.WaitForTransitionAsync(CancellationToken.None);

        Assert.True(activated);
        Assert.Single(logger.WithEvent(22));
        Assert.Equal([second.ViewModel, third.ViewModel, first.ViewModel], surface.Stack.History);
    }

    [Fact]
    public async Task Activate_TargetClosesBeforeHandoff_LeavesItClosed()
    {
        var surface = new FakeTransitionSurface();
        var model = new FakeModel();
        var target = new FakePage(surface, model);
        var current = new FakePage(surface);
        surface.Stack.Show(target);
        surface.Stack.Show(current);
        Assert.True(surface.Stack.Activate(model));
        await surface.WaitForStartAsync();

        Assert.True(await surface.Stack.RequestCloseAsync(target));
        surface.Release();
        await surface.Stack.WaitForTransitionAsync(TestContext.Current.CancellationToken);

        Assert.Same(current.ViewModel, Assert.Single(surface.Stack.History));
        Assert.Equal(1, model.LoadedCount);
        Assert.Equal(1, model.ClosedCount);
    }

    [Fact]
    public async Task Activate_WithTransition_AnimatesForwardBeforePresenting()
    {
        var surface = new FakeTransitionSurface();
        var first = new FakePage(surface);
        var second = new FakePage(surface);
        surface.Stack.Show(first);
        surface.Stack.Show(second);

        var activated = surface.Stack.Activate(first.ViewModel);
        var currentDuringAnimation = surface.Stack.Current;
        surface.Release();
        await surface.Stack.WaitForTransitionAsync(CancellationToken.None);

        Assert.True(activated);
        Assert.True(surface.Forward);
        Assert.Same(second, currentDuringAnimation);
        Assert.Same(first, surface.Stack.Current);
        Assert.Equal([second.ViewModel, first.ViewModel], surface.Stack.History);
    }

    [Fact]
    public async Task CanGoBack_DuringTransition_IsFalseAndRaisesChanges()
    {
        var surface = new FakeTransitionSurface();
        var first = new FakePage(surface);
        var second = new FakePage(surface);
        var third = new FakePage(surface);
        surface.Stack.Show(first);
        surface.Stack.Show(second);
        var changes = new List<bool>();
        surface.Stack.TransitionChanged += (_, _) => changes.Add(surface.Stack.CanGoBack);

        var show = surface.Stack.ShowAsync(third, null, NavigationAction.Push, CancellationToken.None);
        var canPopDuring = surface.Stack.CanPop;
        var canGoBackDuring = surface.Stack.CanGoBack;
        surface.Release();
        await show;

        Assert.True(canPopDuring);
        Assert.False(canGoBackDuring);
        Assert.Equal([false, true], changes);
        Assert.True(surface.Stack.CanGoBack);
    }

    [Fact]
    public async Task Clear_OwnerlessTransition_CancelsPendingHandoff()
    {
        var surface = new FakeTransitionSurface();
        var destination = new FakePage(surface);
        var pending = surface.Stack.ShowAsync(destination, null, NavigationAction.Push, CancellationToken.None);

        surface.Stack.Clear();
        surface.Release();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        Assert.True(surface.Token.IsCancellationRequested);
        Assert.Empty(surface.Stack.History);
        Assert.Null(surface.CurrentView);
    }

    [Fact]
    public async Task ShowAsync_CallerCancelsAfterHandoff_CompletesTransition()
    {
        var surface = new FakeRevealSurface();
        var destination = new FakePage(surface);
        using var cancellation = new CancellationTokenSource();
        var pending = surface.Stack.ShowAsync(destination, null, NavigationAction.Push, cancellation.Token);

        cancellation.Cancel();
        surface.Release();
        await pending;

        Assert.Same(destination, surface.Stack.Current);
        Assert.False(surface.Token.IsCancellationRequested);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Clear_AfterHandoff_CancelsTransition(bool handleCancellation)
    {
        var surface = new FakeRevealSurface(handleCancellation);
        var destination = new FakePage(surface);
        var pending = surface.Stack.ShowAsync(destination, null, NavigationAction.Push, CancellationToken.None);

        surface.Stack.Clear();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        Assert.Empty(surface.Stack.History);
        Assert.True(surface.Token.IsCancellationRequested);
    }

    // Represents a native popup whose visual is presented outside the navigation host.
    private class SelfPresentedPage(FakeNavigationSurface host) : FakePage(host)
    {
        /// <inheritdoc />
        public override bool UsesNavigationTransition => false;
    }
}
