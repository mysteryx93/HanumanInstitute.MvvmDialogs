using Avalonia.VisualTree;
using FluentAvalonia.Styling;
using static HanumanInstitute.MvvmDialogs.Avalonia.Tests.NavigationLayouts;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

[Trait("Category", "Integration")]
public class NavigationPresenterTests : IAsyncDisposable
{
    private readonly HeadlessSession _ui = new();

    /// <summary>
    /// Releases the dispatcher session owned by this test instance.
    /// </summary>
    public ValueTask DisposeAsync() => _ui.DisposeAsync();

    [Theory(Explicit = true)]
    [InlineData(false)]
    [InlineData(true)]
    public Task ShowAsync_CustomLayout_UsesPresenterAnimation(bool overrideTransition) =>
        _ui.Run(async () =>
        {
            Application.Current.Styles.Add(new FluentAvaloniaTheme());
            var supplied = new FakePageTransition();
            var own = new FakePageTransition();
            var root = new CustomLayout();
            if (overrideTransition)
            {
                root.NavigationPresenter.PageTransition = own;
            }
            var window = new Window { Content = root, Width = 600, Height = 450 };
            var manager = new DialogManager(LayoutLocator(root)) { DefaultPageTransition = supplied };
            var first = new FirstViewModel();
            var second = new SecondViewModel();
            manager.Show(null, first);
            _ui.ShowWindow(window);
            Dispatcher.UIThread.RunJobs();

            await manager.ShowAsync(first, second);
            await manager.Navigations[0].GoBackAsync();

            var used = overrideTransition ? own : supplied;
            var unused = overrideTransition ? supplied : own;
            Assert.Equal([true, false], used.Steps.Select(x => x.Forward));
            Assert.All(used.Steps, step =>
            {
                Assert.NotNull(step.From);
                Assert.NotNull(step.To);
            });
            Assert.Empty(unused.Steps);
            Assert.Same(first, manager.Navigations[0].CurrentViewModel);
        });

    [Fact(Explicit = true)]
    public Task ShowAsync_CustomTransition_UsesRootTransition() =>
        _ui.Run(async () =>
        {
            var supplied = new FakePageTransition();
            var root = new FakeCustomTransitionLayout();
            var manager = new DialogManager(LayoutLocator(root)) { DefaultPageTransition = supplied };
            var first = new FirstViewModel();
            var second = new SecondViewModel();
            manager.Show(null, first);

            await manager.ShowAsync(first, second);
            await manager.Navigations[0].GoBackAsync();

            Assert.Equal([true, true, false], root.Directions);
            Assert.Empty(supplied.Steps);
        });

    [Fact(Explicit = true)]
    public Task Show_WithTransition_AnimatesWithoutWaitingAndQueuesDuringIt() =>
        _ui.Run(async () =>
        {
            var root = new FakeBlockingTransitionLayout();
            var manager = new DialogManager(LayoutLocator(root));
            var first = new FirstViewModel();
            var second = new SecondViewModel();
            var third = new ThirdViewModel();
            manager.Show(null, first);
            await root.ReleaseAsync();
            var navigation = manager.GetNavigation(first)!;

            manager.Show(first, second);
            var historyDuringTransition = navigation.History.ToArray();
            manager.Show(first, third);
            await root.ReleaseAsync();
            await root.ReleaseAsync();

            Assert.Equal([first], historyDuringTransition);
            Assert.Equal([first, second, third], navigation.History);
        });

    [Theory(Explicit = true)]
    [InlineData(true)]
    [InlineData(false)]
    public Task ShowAsync_BuiltInPresenter_UsesTheConfiguredTransition(bool desktop) =>
        _ui.Run(async () =>
        {
            Application.Current.Styles.Add(new FluentAvaloniaTheme());
            var transition = new FakePageTransition();
            Control root = desktop ? NewNavigationWindow() : new NavigationPresenter();
            var window = (root as Window) ?? new Window { Content = root, Width = 600, Height = 450 };
            var manager = new DialogManager(LayoutLocator(root)) { DefaultPageTransition = transition };
            var first = new FirstViewModel();
            var second = new SecondViewModel();
            manager.Show(null, first);
            _ui.ShowWindow(window);
            Dispatcher.UIThread.RunJobs();

            var firstView = manager.Navigations[0].CurrentView;
            await manager.ShowAsync(first, second);
            var secondView = manager.Navigations[0].CurrentView;
            await manager.Navigations[0].GoBackAsync();

            Assert.Equal([(true, (object)firstView, (object)secondView), (false, secondView, firstView)], transition.Steps);
            Assert.Same(first, manager.Navigations[0].CurrentViewModel);
            Assert.Same(root, manager.Navigations[0].View);
        });

    [Fact(Explicit = true)]
    public Task TransitionAsync_HandoffDisplaysNothing_KeepsOutgoingSlotForNextChange() =>
        _ui.Run(async () =>
        {
            var (presenter, steps) = ShowPresenter();
            var first = new UserControl();
            var second = new UserControl();
            presenter.Display(first);

            await presenter.TransitionAsync(new(() => false, isForward: true, () => null), CancellationToken.None);
            await presenter.TransitionAsync(new(() => SetView(presenter, second), isForward: true, () => null), CancellationToken.None);

            Assert.Equal([(true, (object)first, (object)second)], steps);
            Assert.DoesNotContain(first, presenter.GetVisualDescendants());
            Assert.Contains(second, presenter.GetVisualDescendants());
        });

    [Fact(Explicit = true)]
    public Task TransitionAsync_HandoffReturnsToOutgoingView_SkipsAnimation() =>
        _ui.Run(async () =>
        {
            var (presenter, steps) = ShowPresenter();
            var first = new UserControl();
            var second = new UserControl();
            presenter.Display(first);

            await presenter.TransitionAsync(new(() =>
            {
                presenter.Display(second);
                return SetView(presenter, first);
            }, isForward: true, () => null), CancellationToken.None);

            Assert.Empty(steps);
            Assert.Contains(first, presenter.GetVisualDescendants());
            Assert.DoesNotContain(second, presenter.GetVisualDescendants());
        });

    [Fact(Explicit = true)]
    public Task TransitionAsync_PageDeclaresTransition_OpensAndClosesWithIt() =>
        _ui.Run(async () =>
        {
            var (presenter, steps) = ShowPresenter();
            var own = new FakePageTransition();
            var first = new UserControl();
            var second = new UserControl();
            presenter.Display(first);

            await presenter.TransitionAsync(new(() => SetView(presenter, second), isForward: true, () => own), CancellationToken.None);
            await presenter.TransitionAsync(new(() => SetView(presenter, first), isForward: false, () => own), CancellationToken.None);

            Assert.Empty(steps);
            Assert.Equal([(true, (object)first, (object)second), (false, second, first)], own.Steps);
        });

    [Fact(Explicit = true)]
    public Task TransitionAsync_PageDeclaresNullTransition_ChangesWithoutAnimation() =>
        _ui.Run(async () =>
        {
            var (presenter, steps) = ShowPresenter();
            var first = new UserControl();
            var second = new UserControl();
            presenter.Display(first);

            await presenter.TransitionAsync(new(() => SetView(presenter, second), isForward: true, () => NullTransition.Instance), CancellationToken.None);
            var shownSecond = presenter.GetVisualDescendants().Contains(second) && !presenter.GetVisualDescendants().Contains(first);
            await presenter.TransitionAsync(new(() => SetView(presenter, first), isForward: false, () => NullTransition.Instance), CancellationToken.None);

            Assert.Empty(steps);
            Assert.True(shownSecond);
            Assert.Contains(first, presenter.GetVisualDescendants());
            Assert.DoesNotContain(second, presenter.GetVisualDescendants());
        });

    [Fact(Explicit = true)]
    public Task TransitionAsync_PresenterWithoutDefault_AnimatesOnlyDeclaringPages() =>
        _ui.Run(async () =>
        {
            var (presenter, steps) = ShowPresenter();
            presenter.PageTransition = null;
            var own = new FakePageTransition();
            var first = new UserControl();
            var second = new UserControl();
            var third = new UserControl();
            presenter.Display(first);

            await presenter.TransitionAsync(new(() => SetView(presenter, second), isForward: true, () => own), CancellationToken.None);
            await presenter.TransitionAsync(new(() => SetView(presenter, third), isForward: true, () => null), CancellationToken.None);

            Assert.Empty(steps);
            Assert.Equal([(true, (object)first, (object)second)], own.Steps);
            Assert.Contains(third, presenter.GetVisualDescendants());
        });

    [Fact(Explicit = true)]
    public Task GoBackAsync_PageDeclaresTransition_ReversesItAndNullUsesPresenter() =>
        _ui.Run(async () =>
        {
            Application.Current.Styles.Add(new FluentAvaloniaTheme());
            var own = new FakePageTransition();
            var host = new FakePageTransition();
            var window = NewNavigationWindow();
            var manager = new DialogManager(LayoutLocator(window)) { DefaultPageTransition = host };
            var service = new DialogService(manager);
            var first = new FirstViewModel();
            var second = new SecondViewModel();
            service.Show(null, first);
            _ui.ShowWindow(window);
            Dispatcher.UIThread.RunJobs();
            await service.ShowAsync(first, second);
            var secondView = manager.Navigations[0].CurrentView!;
            PageNavigation.SetTransition(secondView, own);

            await manager.Navigations[0].GoBackAsync();
            PageNavigation.SetTransition(secondView, null);
            await service.ShowAsync(first, second);
            await manager.Navigations[0].GoBackAsync();

            Assert.Equal([false], own.Steps.Select(x => x.Forward));
            Assert.Equal([true, true, false], host.Steps.Select(x => x.Forward));
        });

    // Attaches a presenter whose transition records the slot contents it animates.
    private (NavigationPresenter Presenter, List<(bool Forward, object From, object To)> Steps) ShowPresenter()
    {
        var transition = new FakePageTransition();
        var presenter = new NavigationPresenter { PageTransition = transition };
        _ui.ShowWindow(new Window { Content = presenter, Width = 600, Height = 450 });
        Dispatcher.UIThread.RunJobs();
        return (presenter, transition.Steps);
    }

    private static bool SetView(NavigationPresenter presenter, UserControl view)
    {
        presenter.Display(view);
        return true;
    }

}
