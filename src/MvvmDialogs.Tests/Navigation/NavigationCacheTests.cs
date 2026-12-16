using System.Runtime.CompilerServices;
using static HanumanInstitute.MvvmDialogs.Tests.Navigation.FakeNavigationSurface;

namespace HanumanInstitute.MvvmDialogs.Tests.Navigation;

public class NavigationCacheTests
{
    private readonly FakeNavigationSurface _host = new();
    private NavigationStack<FakePage, object> Stack => _host.Stack;

    [Fact]
    public async Task GoBackAsync_MixedViewCacheModes_UsesEachPagesRetention()
    {
        var strong = new FakePage(_host);
        var weak = new FakePage(_host);
        var uncached = new FakePage(_host);
        var strongView = ShowAndTrackView(strong, NavigationViewCacheMode.StrongCache);
        var weakView = ShowAndTrackView(weak, NavigationViewCacheMode.WeakCache);
        uncached.DeclaredViewCacheMode = NavigationViewCacheMode.NoCache;
        Stack.Show(uncached);
        var uncachedView = _host.CurrentView;
        Stack.Show(new FakePage(_host));
        CollectViews();

        var weakViewCollected = !weakView.IsAlive;
        await Stack.GoBackAsync();
        var recreatedUncached = _host.CurrentView;
        await Stack.GoBackAsync();
        var revealedWeak = Stack.Current;
        await Stack.GoBackAsync();

        Assert.NotSame(uncachedView, recreatedUncached);
        Assert.True(weakViewCollected);
        Assert.Same(weak, revealedWeak);
        Assert.Same(strongView.Target, _host.CurrentView);
    }

    [Theory]
    [InlineData(NavigationAction.Replace)]
    [InlineData(NavigationAction.Reset)]
    public void Show_RetiredPageWithStrongCache_ReleasesItsView(NavigationAction history)
    {
        var retired = new FakePage(_host);
        var view = ShowAndTrackView(retired, NavigationViewCacheMode.StrongCache);
        var next = new FakePage(_host);

        Stack.Show(next, history);
        CollectViews();

        Assert.False(view.IsAlive);
        GC.KeepAlive(retired);
    }

    [Fact]
    public void Clear_PageWithStrongCache_ReleasesItsView()
    {
        var retired = new FakePage(_host);
        var view = ShowAndTrackView(retired, NavigationViewCacheMode.StrongCache);

        Stack.Clear();
        CollectViews();

        Assert.False(view.IsAlive);
        GC.KeepAlive(retired);
    }

    [Fact]
    public async Task GoBackAsync_PageWithStrongCache_ReleasesItsView()
    {
        var retired = new FakePage(_host);
        Stack.Show(new FakePage(_host));
        var view = ShowAndTrackView(retired, NavigationViewCacheMode.StrongCache);

        var back = await Stack.GoBackAsync();
        CollectViews();

        Assert.True(back);
        Assert.False(view.IsAlive);
        GC.KeepAlive(retired);
    }

    [Fact]
    public void Show_RewrapStrongCacheAsWeak_ReusesViewWithoutPinningIt()
    {
        var previous = new FakePage(_host);
        var view = ShowAndTrackView(previous, NavigationViewCacheMode.StrongCache);
        var replacement = new FakePage(_host, previous.ViewModel);

        replacement.DeclaredViewCacheMode = NavigationViewCacheMode.WeakCache;
        Stack.Show(replacement);
        var reusedView = IsCurrentView(view);
        Stack.Show(new FakePage(_host));
        CollectViews();

        Assert.True(reusedView);
        Assert.False(view.IsAlive);
        GC.KeepAlive(previous);
        GC.KeepAlive(replacement);
    }

    // Keeps the view local out of the caller's stack frame during collection checks.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private WeakReference ShowAndTrackView(FakePage page, NavigationViewCacheMode cache)
    {
        page.DeclaredViewCacheMode = cache;
        Stack.Show(page);
        return new WeakReference(_host.CurrentView);
    }

    // Compares the views without retaining the weak target in the caller.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private bool IsCurrentView(WeakReference view) => ReferenceEquals(view.Target, _host.CurrentView);

    // Collects views after any finalizers release their references.
    private static void CollectViews()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }
}