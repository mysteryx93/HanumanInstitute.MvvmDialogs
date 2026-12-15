using System.Linq;

namespace HanumanInstitute.MvvmDialogs.WinUI.Tests;

[Collection(nameof(WinUiCollection))]
[Trait("Category", "Integration")]
public partial class WindowTests(WinUiSession session)
{
    private StrongViewLocator Locator { get; } = new();

    [Fact(Explicit = true)]
    public Task ShowAsync_TwoWindows_RoutesPagesByOwnerAndPromotesNextMainWindow() => session.RunAsync(async () =>
    {
        Locator.Register<FakeDialogModel, Grid>();
        var manager = new DialogManager(Locator);
        var service = new DialogService(manager);
        var first = new FakeDialogModel();
        var second = new FakeDialogModel();
        var child = new FakeDialogModel();
        try
        {
            await service.ShowAsync(null, first);
            await service.ShowAsync(first, second, NavigationAction.NewWindow);

            await service.ShowAsync(second, child);

            Assert.Same(first, manager.GetMainWindow()?.ViewModel);
            Assert.Same(manager.GetNavigation(second), manager.GetNavigation(child));
            Assert.Same(child, manager.Navigations[1].CurrentView?.DataContext);
            manager.Navigations[0].Window!.Close();
            Assert.Null(manager.GetNavigation(first));
            Assert.Same(child, manager.GetMainWindow()?.ViewModel);
            Assert.True(await Assert.Single(manager.Navigations).GoBackAsync());
            Assert.Same(second, manager.GetMainWindow()?.ViewModel);
        }
        finally
        {
            CloseWindows(manager);
        }
    });

    [Fact(Explicit = true)]
    public Task ShowAsync_CustomLayout_PreservesWindowTitleAndRoutesTransitionToNestedPresenter() => session.RunAsync(async () =>
    {
        var presenter = new NavigationPresenter();
        var layout = new Border { Child = presenter };
        Locator.Register<NavigationManager, Border>(() => layout);
        Locator.RegisterWindow<NavigationManager, Window>(() => new Window { Title = "My app" });
        Locator.Register<FakeDialogModel, Grid>();
        var manager = new DialogManager(Locator);
        var model = new FakeDialogModel();
        try
        {
            await manager.ShowAsync(null, model);
            var navigation = Assert.Single(manager.Navigations);
            Assert.Equal("My app", navigation.Window!.Title);
            Assert.Same(navigation, layout.DataContext);
            var transition = new NullTransition();
            await manager.SetPageTransitionAsync(model, transition);
            Assert.Same(transition, presenter.PageTransition);
        }
        finally
        {
            CloseWindows(manager);
        }
    });

    [Fact(Explicit = true)]
    public Task ShowAsync_InvalidLayout_ClosesAllocatedWindowAndReleasesNavigation() => session.RunAsync(async () =>
    {
        var window = new Window();
        var closed = false;
        window.Closed += (_, _) => closed = true;
        FrameworkElement layout = new Grid();
        Locator.RegisterWindow<NavigationManager, Window>(() => closed ? new Window() : window);
        Locator.Register<NavigationManager, FrameworkElement>(() => layout);
        Locator.Register<FakeDialogModel, Grid>();
        var manager = new DialogManager(Locator);
        var model = new FakeDialogModel();
        try
        {
            Func<Task> show = () => manager.ShowAsync(null, model);

            await Assert.ThrowsAsync<InvalidOperationException>(show);
            Assert.Empty(manager.Navigations);
            Assert.Null(manager.FindViewByViewModel(model));
            Assert.True(closed);

            layout = new NavigationPresenter();
            await manager.ShowAsync(null, model);
            Assert.Same(model, Assert.Single(manager.Navigations).CurrentViewModel);
        }
        finally
        {
            CloseWindows(manager);
            if (!closed)
            {
                window.Close();
            }
        }
    });

    [Fact(Explicit = true)]
    public Task ShowDialogAsync_ContentDialog_ModelCloseReturnsResultAndRestoresOwner() => session.RunAsync(async () =>
    {
        var popup = new ContentDialog { Title = "Confirm", CloseButtonText = "Close" };
        var opened = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        popup.Opened += (_, _) => opened.SetResult();
        Locator.Register<FakeDialogModel, Grid>();
        Locator.Register<PromptModel, ContentDialog>(() => popup);
        var manager = new DialogManager(Locator);
        var service = new DialogService(manager);
        var root = new FakeDialogModel();
        var prompt = new PromptModel();
        try
        {
            await service.ShowAsync(null, root);
            var pending = service.ShowDialogAsync(root, prompt);
            var first = await Task.WhenAny(pending, opened.Task);
            await first;
            Assert.Same(prompt, popup.DataContext);
            Assert.True(opened.Task.IsCompletedSuccessfully);

            prompt.DialogResult = true;
            prompt.Close();

            Assert.True(await pending);
            Assert.Same(root, manager.GetMainWindow()?.ViewModel);
            Assert.Null(manager.GetNavigation(prompt));
        }
        finally
        {
            CloseWindows(manager);
        }
    });

    [Fact(Explicit = true)]
    public Task ShowAsync_NonModalContentDialog_RejectsAndKeepsCurrentPage() => session.RunAsync(async () =>
    {
        Locator.Register<FakeDialogModel, Grid>();
        Locator.Register<PromptModel, ContentDialog>();
        var manager = new DialogManager(Locator);
        var root = new FakeDialogModel();
        var prompt = new PromptModel();
        try
        {
            await manager.ShowAsync(null, root);

            Func<Task> show = () => manager.ShowAsync(root, prompt);

            await Assert.ThrowsAsync<InvalidOperationException>(show);
            Assert.Same(root, manager.GetMainWindow()?.ViewModel);
            Assert.Null(manager.FindViewByViewModel(prompt));
        }
        finally
        {
            CloseWindows(manager);
        }
    });

    [Fact(Explicit = true)]
    public Task GoBackAsync_PageOptsOutOfCaching_RecreatesAndRebindsView() => session.RunAsync(async () =>
    {
        Locator.Register<FakeDialogModel, Grid>();
        var manager = new DialogManager(Locator) { DefaultCacheMode = NavigationCacheMode.StrongCache };
        var root = new FakeDialogModel();
        try
        {
            await manager.ShowAsync(null, root);
            var navigation = Assert.Single(manager.Navigations);
            var original = navigation.CurrentView!;
            PageNavigation.SetCacheMode(original, NavigationCacheMode.NoCache);
            await manager.ShowAsync(root, new FakeDialogModel());

            var returned = await navigation.GoBackAsync();

            Assert.True(returned);
            Assert.NotSame(original, navigation.CurrentView);
            Assert.Same(root, navigation.CurrentView?.DataContext);
            Assert.Equal(1, root.Loads);
        }
        finally
        {
            CloseWindows(manager);
        }
    });

    [Fact(Explicit = true)]
    public Task SelectTemplate_RecycledPresenter_UpdatesMappedThenFallsBackToUnmappedItem() => session.RunAsync(() =>
    {
        Locator.Register<FakeDialogModel, Grid>();
        var first = new FakeDialogModel();
        var second = new FakeDialogModel();
        var template = new DataTemplate();
        var selector = new ViewLocatorTemplateSelector { ViewLocator = Locator, Template = template };
        var host = new ViewLocatorPresenter { ViewLocator = Locator, DataContext = first };
        Assert.Same(template, selector.SelectTemplate(first, host));
        Assert.Same(first, Assert.IsType<Grid>(host.Content).DataContext);

        host.DataContext = second;
        Assert.Same(second, Assert.IsType<Grid>(host.Content).DataContext);
        var unmapped = new PromptModel();
        host.DataContext = unmapped;

        Assert.Null(selector.SelectTemplate(unmapped));
        Assert.Same(unmapped, host.Content);
        return Task.CompletedTask;
    });

    [Fact(Explicit = true)]
    public Task GoBackAsync_PageDeclaresTransition_OverridesDefaultInBothDirections() => session.RunAsync(async () =>
    {
        var transition = new FakePageTransition();
        var destination = new Grid();
        PageNavigation.SetTransition(destination, transition);
        var first = new Grid();
        var arranged = WaitForLayoutAsync(first);
        Locator.Register<FakeDialogModel, Grid>(() => first);
        Locator.Register<PromptModel, Grid>(() => destination);
        var manager = new DialogManager(Locator, pageTransition: new NullTransition());
        var root = new FakeDialogModel();
        try
        {
            await manager.ShowAsync(null, root);
            var navigation = Assert.Single(manager.Navigations);
            await arranged;

            await manager.ShowAsync(root, new PromptModel());
            await navigation.GoBackAsync();

            Assert.Equal([true, false], transition.Directions);
            Assert.Same(root, navigation.CurrentViewModel);
        }
        finally
        {
            CloseWindows(manager);
        }
    });

    [Fact(Explicit = true)]
    public Task ShowAsync_AnimationFails_RestoresInputAndKeepsDestinationNavigable() => session.RunAsync(async () =>
    {
        var first = new Grid();
        var arranged = WaitForLayoutAsync(first);
        Locator.Register<FakeDialogModel, Grid>(() => first);
        Locator.Register<PromptModel, Grid>();
        var transition = new FakePageTransition { Failure = new InvalidOperationException("Animation failed.") };
        var manager = new DialogManager(Locator, pageTransition: transition);
        var root = new FakeDialogModel();
        var child = new PromptModel();
        try
        {
            await manager.ShowAsync(null, root);
            await arranged;
            var navigation = Assert.Single(manager.Navigations);
            var presenter = Assert.IsType<NavigationPresenter>(navigation.Window!.Content);
            var host = Assert.IsType<Grid>(presenter.Content);

            Func<Task> show = () => manager.ShowAsync(root, child);

            Assert.Same(transition.Failure, await Assert.ThrowsAsync<InvalidOperationException>(show));
            Assert.True(host.IsHitTestVisible);
            Assert.All(host.Children, slot => Assert.Equal(0, Canvas.GetZIndex(slot)));
            Assert.Same(child, navigation.CurrentView?.DataContext);
            Assert.Same(navigation, manager.GetNavigation(child));
            transition.Failure = null;
            Assert.True(await navigation.GoBackAsync());
            Assert.Equal([true, false], transition.Directions);
            Assert.Same(root, navigation.CurrentViewModel);
        }
        finally
        {
            CloseWindows(manager);
        }
    });

    [Fact(Explicit = true)]
    public Task ShowAsync_ReplaceThenReset_ReleasesRetiredPagesAndUpdatesLayoutHistory() => session.RunAsync(async () =>
    {
        Locator.Register<FakeDialogModel, Grid>();
        var manager = new DialogManager(Locator);
        var root = new FakeDialogModel();
        var child = new FakeDialogModel();
        var replacement = new FakeDialogModel();
        try
        {
            await manager.ShowAsync(null, root);
            var navigation = Assert.Single(manager.Navigations);
            var history = navigation.History;
            await manager.ShowAsync(root, child);

            await manager.ShowAsync(child, replacement, NavigationAction.Replace);

            Assert.Equal(new[] { root, replacement }, history);
            Assert.Null(manager.GetNavigation(child));
            Assert.True(navigation.CanGoBack);
            await manager.ShowAsync(replacement, child, NavigationAction.Reset);
            Assert.Same(child, Assert.Single(history));
            Assert.Same(child, navigation.CurrentView?.DataContext);
            Assert.Equal(2, child.Loads);
            Assert.Null(manager.GetNavigation(root));
            Assert.Null(manager.GetNavigation(replacement));
            Assert.False(navigation.CanGoBack);
        }
        finally
        {
            CloseWindows(manager);
        }
    });

    [Fact(Explicit = true)]
    public Task ShowDialogAsync_ModalStack_BackRespectsVetoAndRestoresEachOwner() => session.RunAsync(async () =>
    {
        Locator.Register<FakeDialogModel, Grid>();
        Locator.Register<FakeConfirmingDialogModel, Grid>();
        var manager = new DialogManager(Locator);
        var service = new DialogService(manager);
        var root = new FakeDialogModel();
        var parent = new FakeDialogModel { DialogResult = false };
        var child = new FakeConfirmingDialogModel { DialogResult = true };
        try
        {
            await manager.ShowAsync(null, root);
            var navigation = Assert.Single(manager.Navigations);
            var outer = service.ShowDialogAsync(root, parent);
            var inner = service.ShowDialogAsync(parent, child);

            Assert.False(await navigation.GoBackAsync());

            Assert.Same(child, navigation.CurrentView?.DataContext);
            Assert.False(inner.IsCompleted);
            child.Approval = Task.FromResult(true);
            Assert.True(await navigation.GoBackAsync());
            Assert.True(await inner);
            Assert.Equal(1, child.Closes);
            Assert.Same(parent, navigation.CurrentView?.DataContext);
            Assert.False(outer.IsCompleted);
            parent.Close();
            Assert.False(await outer);
            Assert.Same(root, navigation.CurrentViewModel);
        }
        finally
        {
            CloseWindows(manager);
        }
    });

    private static Task WaitForLayoutAsync(FrameworkElement page)
    {
        var arranged = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        page.SizeChanged += (_, args) =>
        {
            if (args.NewSize.Width > 0 && args.NewSize.Height > 0)
            {
                arranged.TrySetResult();
            }
        };
        return arranged.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }

    private partial class PromptModel : FakeDialogModel;

    private static void CloseWindows(DialogManager manager)
    {
        foreach (var navigation in manager.Navigations.ToArray())
        {
            navigation.Window!.Close();
        }
    }
}
