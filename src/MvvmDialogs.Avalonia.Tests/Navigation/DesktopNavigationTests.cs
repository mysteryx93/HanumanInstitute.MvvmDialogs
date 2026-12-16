using Avalonia.VisualTree;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

[Trait("Category", "Integration")]
public class DesktopNavigationTests : IAsyncDisposable
{
    private readonly HeadlessSession _ui = new(typeof(HeadlessDesktopApplication));

    public ValueTask DisposeAsync() => _ui.DisposeAsync();

    private static ViewLocatorBase CreateLocator() => new() { ForceSinglePageNavigation = true };

    [Fact(Explicit = true)]
    public Task Constructor_DesktopNavigation_OpensNoWindowUntilShown() =>
        RunDesktop(manager =>
        {
            Assert.True(manager.OpensWindows);
            Assert.Empty(manager.Navigations);
        });

    [Fact(Explicit = true)]
    public Task Show_OwnerlessFirst_OpensMainWindow() =>
        RunDesktop(manager =>
        {
            var first = new FirstViewModel();

            manager.Show(null, first);

            var window = Assert.IsType<Window>(Assert.Single(manager.Navigations).Window);
            Assert.True(window.IsVisible);
            Assert.Contains("navigation-window", window.Classes);
            Assert.Equal([first], manager.Navigations[0].History);
            Assert.Same(window, HeadlessDesktopApplication.Lifetime.MainWindow);
        });

    [Fact(Explicit = true)]
    public Task Show_OwnerlessWithWindowOpen_NavigatesInMainWindow() =>
        RunDesktop(manager =>
        {
            var first = new FirstViewModel();
            var second = new SecondViewModel();
            manager.Show(null, first);

            manager.Show(null, second);

            Assert.Equal([first, second], Assert.Single(manager.Navigations).History);
        });

    [Fact(Explicit = true)]
    public Task Show_NewWindow_OpensWindowWithItsOwnHistory() =>
        RunDesktop(manager =>
        {
            var main = new FirstViewModel();
            var debug = new SecondViewModel();
            manager.Show(null, main);

            manager.Show(main, debug, NavigationAction.NewWindow);

            Assert.Equal(2, manager.Navigations.Count);
            var debugWindow = Assert.IsType<Window>(manager.Navigations[1].Window);
            Assert.True(debugWindow.IsVisible);
            Assert.Equal([main], manager.Navigations[0].History);
            Assert.Equal([debug], manager.Navigations[1].History);
            Assert.NotSame(debugWindow, HeadlessDesktopApplication.Lifetime.MainWindow);
        });

    [Fact(Explicit = true)]
    public Task Show_Owned_NavigatesInOwnersWindow() =>
        RunDesktop(manager =>
        {
            var main = new FirstViewModel();
            var debug = new SecondViewModel();
            var mainChild = new ThirdViewModel();
            var debugChild = new ThirdViewModel();
            manager.Show(null, main);
            manager.Show(null, debug, NavigationAction.NewWindow);

            manager.Show(main, mainChild);
            manager.Show(debug, debugChild);

            Assert.Equal([main, mainChild], manager.GetNavigation(mainChild)!.History);
            Assert.Equal([debug, debugChild], manager.GetNavigation(debugChild)!.History);
            Assert.NotSame(manager.GetNavigation(main), manager.GetNavigation(debug));
        });

    [Fact(Explicit = true)]
    public Task Show_OwnerlessFromSecondaryWindow_NavigatesInMainWindow() =>
        RunDesktop(manager =>
        {
            var main = new FirstViewModel();
            var debug = new SecondViewModel();
            var page = new ThirdViewModel();
            manager.Show(null, main);
            manager.Show(null, debug, NavigationAction.NewWindow);

            manager.Show(null, page);

            Assert.Equal([main, page], manager.Navigations[0].History);
            Assert.Equal([debug], manager.Navigations[1].History);
        });

    [Fact(Explicit = true)]
    public Task MainWindowClosed_OwnerlessNavigatesInNextOldestWindow() =>
        RunDesktop(manager =>
        {
            var main = new FirstViewModel();
            var debug = new SecondViewModel();
            var page = new ThirdViewModel();
            manager.Show(null, main);
            manager.Show(null, debug, NavigationAction.NewWindow);
            manager.Navigations[0].Window!.Close();

            manager.Show(null, page);

            Assert.Equal([debug, page], Assert.Single(manager.Navigations).History);
            Assert.Same(manager.Navigations[0].Window, HeadlessDesktopApplication.Lifetime.MainWindow);
        });

    [Fact(Explicit = true)]
    public Task Show_ControlLayout_HostsLayoutInEachWindow() =>
        _ui.Run(() =>
        {
            var manager = new DialogManager(new FakeNavigationRootLocator<DesktopNavigationLayout>());

            manager.Show(null, new FirstViewModel());
            manager.Show(null, new SecondViewModel(), NavigationAction.NewWindow);

            var layouts = manager.Navigations.Select(x => Assert.IsType<DesktopNavigationLayout>(x.Window!.Content)).ToArray();
            Assert.NotSame(layouts[0], layouts[1]);
            Assert.Same(manager.Navigations[0], layouts[0].DataContext);
            Assert.Same(manager.Navigations[0].CurrentView, layouts[0].NavigationPresenter.GetVisualDescendants().OfType<FirstView>().Single());
            CloseAll(manager);
        });

    [Fact(Explicit = true)]
    public Task Show_WindowLayout_UsesItAsTheWindow() =>
        _ui.Run(() =>
        {
            var manager = new DialogManager(new FakeNavigationRootLocator<TestWindow>());

            manager.Show(null, new FirstViewModel());

            var window = Assert.IsType<TestWindow>(manager.Navigations[0].Window);
            Assert.IsType<NavigationPresenter>(window.Content);
            Assert.Same(manager.Navigations[0], window.DataContext);
            CloseAll(manager);
        });

    [Theory(Explicit = true)]
    [InlineData(false)]
    [InlineData(true)]
    public Task Show_LayoutAndWindowRegistered_PlacesLayoutInWindow(bool separateRegistrations) =>
        _ui.Run(() =>
        {
            var locator = new StrongViewLocator { ForceSinglePageNavigation = true };
            locator.Register<FirstViewModel, FirstView>();
            if (separateRegistrations)
            {
                locator.RegisterNavigationLayout<DesktopNavigationLayout>();
                locator.RegisterNavigationWindow<TestWindow>();
            }
            else
            {
                locator.Register<NavigationManager, DesktopNavigationLayout, TestWindow>();
            }
            var manager = new DialogManager(locator);

            manager.Show(null, new FirstViewModel());

            var window = Assert.IsType<TestWindow>(manager.Navigations[0].Window);
            var layout = Assert.IsType<DesktopNavigationLayout>(window.Content);
            Assert.Same(manager.Navigations[0], layout.DataContext);
            Assert.Same(manager.Navigations[0].CurrentView, layout.NavigationPresenter.GetVisualDescendants().OfType<FirstView>().Single());
            CloseAll(manager);
        });

    [Fact(Explicit = true)]
    public Task DefaultPageTransition_ChangesOpenAndNewWindows_AndHonorsHostOverrides() =>
        _ui.Run(async () =>
        {
            var original = new FakePageTransition();
            var updated = new FakePageTransition();
            var manager = new DialogManager(CreateLocator()) { DefaultPageTransition = original };
            var main = new FirstViewModel();
            var debug = new SecondViewModel();
            manager.Show(null, main);
            try
            {
                manager.DefaultPageTransition = updated;
                manager.Show(null, debug, NavigationAction.NewWindow);
                Dispatcher.UIThread.RunJobs();

                await manager.ShowAsync(main, new ThirdViewModel());
                await manager.ShowAsync(debug, new ThirdViewModel());
                Assert.Empty(original.Steps);
                Assert.Equal([true, true], updated.Steps.Select(x => x.Forward));

                var debugNavigation = manager.Navigations[1];
                debugNavigation.PageTransition = NullTransition.Instance;
                Assert.True(await debugNavigation.GoBackAsync());
                Assert.Equal(2, updated.Steps.Count);

                debugNavigation.PageTransition = null;
                await manager.ShowAsync(debug, new ThirdViewModel());
                Assert.Equal([true, true, true], updated.Steps.Select(x => x.Forward));
            }
            finally
            {
                CloseAll(manager);
            }
        });

    [Fact(Explicit = true)]
    public Task Close_FirstPage_ClosesItsWindow() =>
        RunDesktop(manager =>
        {
            var first = new FirstViewModel();
            manager.Show(null, first);
            var window = manager.Navigations[0].Window!;

            manager.FindViewByViewModel(first)!.Close();

            Assert.False(window.IsVisible);
            Assert.Empty(manager.Navigations);
        });

    [Fact(Explicit = true)]
    public Task WindowClosed_RemovesItsNavigationAndPages() =>
        RunDesktop(manager =>
        {
            var main = new FirstViewModel();
            var debug = new SecondViewModel();
            manager.Show(null, main);
            manager.Show(null, debug, NavigationAction.NewWindow);
            var debugWindow = manager.Navigations[1].Window!;

            debugWindow.Close();

            Assert.Null(manager.FindViewByViewModel(debug));
            Assert.Null(manager.GetNavigation(debug));
            Assert.Same(manager.GetNavigation(main), Assert.Single(manager.Navigations));
        });

    [Fact(Explicit = true)]
    public Task Show_ModelOpenInAnotherWindow_ThrowsAndOpensNoWindow() =>
        RunDesktop(manager =>
        {
            var main = new FirstViewModel();
            var shared = new SecondViewModel();
            manager.Show(null, main);
            manager.Show(main, shared);

            Assert.Throws<InvalidOperationException>(() => manager.Show(null, shared, NavigationAction.NewWindow));

            Assert.Equal([main, shared], Assert.Single(manager.Navigations).History);
            Assert.Same(manager.GetNavigation(main), manager.GetNavigation(shared));
        });

    private Task RunDesktop(Action<DialogManager> test) =>
        _ui.Run(() =>
        {
            var manager = new DialogManager(CreateLocator());
            try
            {
                test(manager);
            }
            finally
            {
                CloseAll(manager);
            }
        });

    // Closes the windows opened by the dialog manager, newest first.
    private static void CloseAll(DialogManager manager)
    {
        foreach (var window in manager.Navigations.Select(x => x.Window).OfType<Window>().Reverse().ToArray())
        {
            window.Close();
        }
    }

    private class TestWindow : Window;
}
