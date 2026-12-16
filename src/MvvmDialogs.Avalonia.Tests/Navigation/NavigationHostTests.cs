using Avalonia.Data;
using Avalonia.Interactivity;
using static HanumanInstitute.MvvmDialogs.Avalonia.Tests.NavigationLayouts;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

[Trait("Category", "Integration")]
public class NavigationHostTests : IAsyncDisposable
{
    private readonly HeadlessSession _ui = new();

    /// <summary>
    /// Releases the dispatcher session owned by this test instance.
    /// </summary>
    public ValueTask DisposeAsync() => _ui.DisposeAsync();

    private IDialogService DialogService => field ??= new DialogService(DialogManager);

    private DialogManager DialogManager => field ??= new(
        new ViewLocatorBase
        {
            ForceSinglePageNavigation = true
        });

    private NavigationManager NavigationManager => DialogManager.Navigations[0];

    [Fact(Explicit = true)]
    public Task Constructor_NoLifetimeWithLayoutAndWindow_AttachesWindowContainingLayout() =>
        _ui.Run(() =>
        {
            var window = new Window();
            var layout = new CustomLayout();
            var locator = new StrongViewLocator { ForceSinglePageNavigation = true };
            locator.RegisterNavigationLayout(() => layout);
            locator.RegisterNavigationWindow(() => window);

            var manager = new DialogManager(locator);

            Assert.Same(window, manager.Navigations[0].View);
            Assert.Same(layout, window.Content);
            Assert.Same(manager.Navigations[0], layout.DataContext);
        });

    [Fact(Explicit = true)]
    public Task AttachView_LayoutWithoutPresenter_Throws() =>
        _ui.Run(() =>
        {
            var navigation = new NavigationManager();

            Assert.Throws<InvalidOperationException>(() => navigation.AttachView(new UserControl()));
        });

    [Fact(Explicit = true)]
    public Task AttachView_WindowWithLayout_PlacesLayoutInWindow() =>
        _ui.Run(() =>
        {
            var navigation = new NavigationManager();
            var window = new Window();
            var layout = new CustomLayout();

            navigation.AttachView(window, layout);

            Assert.Same(layout, window.Content);
            Assert.Same(navigation, window.DataContext);
            Assert.Same(window, navigation.Window);
        });

    [Fact(Explicit = true)]
    public Task WindowClosed_HandAttachedWindowCloses_DetachesBeforeRaising() =>
        _ui.Run(() =>
        {
            var navigation = new NavigationManager();
            var window = _ui.ShowWindow(new Window());
            navigation.AttachView(window);
            var attachedWhenRaised = new List<bool>();
            navigation.WindowClosed += (_, _) => attachedWhenRaised.Add(navigation.IsAttached);

            window.Close();

            Assert.Equal([false], attachedWhenRaised);
            Assert.Null(navigation.Window);
        });

    [Fact(Explicit = true)]
    public Task MappedWindowWithoutLifetime_Closed_ReleasesNavigation() =>
        _ui.Run(() =>
        {
            var window = NewNavigationWindow();
            var manager = new DialogManager(LayoutLocator(window));
            manager.Show(null, new FirstViewModel());
            _ui.ShowWindow(window);
            Dispatcher.UIThread.RunJobs();

            window.Close();

            Assert.Empty(manager.Navigations);
            Assert.Throws<InvalidOperationException>(() => manager.FindNavigation(null));
        });

    [Fact(Explicit = true)]
    public Task Close_3Times_RaiseClosingOnce() =>
        _ui.Run(() =>
        {
            var vm1 = new FirstViewModel();
            var vm2 = new SecondViewModel();
            vm2.ClosingCancel = true;
            vm2.ClosingAsyncCancel = true;

            DialogService.Show(null, vm1);
            var _ = DialogService.ShowDialogAsync(vm1, vm2);
            vm2.OnRequestClose();
            vm2.OnRequestClose();
            vm2.OnRequestClose();

            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, vm2.ClosingRaised);
            Assert.Equal(1, vm2.ClosingAsyncRaised);
            Assert.Equal(0, vm2.ClosedRaised);
        });

    [Fact(Explicit = true)]
    public Task BackRequested_BareRoot_LeavesEventUnhandled() =>
        _ui.Run(() =>
        {
            var window = OpenNavigationWindow();
            var viewModel = new FirstViewModel();
            var args = new RoutedEventArgs(TopLevel.BackRequestedEvent);
            DialogService.Show(null, viewModel);

            window.RaiseEvent(args);

            Assert.False(args.Handled);
            Assert.Same(viewModel, NavigationManager.CurrentViewModel);
        });

    [Fact(Explicit = true)]
    public Task BackRequested_ChildPage_PopsChild() =>
        _ui.Run(() =>
        {
            var window = OpenNavigationWindow();
            var root = new FirstViewModel();
            var args = new RoutedEventArgs(TopLevel.BackRequestedEvent);
            DialogService.Show(null, root);
            DialogService.Show(null, new SecondViewModel());

            window.RaiseEvent(args);

            Assert.True(args.Handled);
            Assert.Same(root, NavigationManager.CurrentViewModel);
            Assert.Single(NavigationManager.History);
        });

    [Fact(Explicit = true)]
    public Task BackRequested_RegisteredAction_DismissesIt() =>
        _ui.Run(async () =>
        {
            var manager = new NavigationManager();
            var actions = manager.CancellableActions;
            var window = _ui.ShowWindow(new Window());
            manager.AttachView(window);
            var dismissed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var dialog = actions.RunAsync(() => dismissed.Task, () => dismissed.SetResult(true));
            var args = new RoutedEventArgs(TopLevel.BackRequestedEvent);

            window.RaiseEvent(args);
            Dispatcher.UIThread.RunJobs();

            Assert.True(args.Handled);
            Assert.True(await dialog.WaitAsync(TimeSpan.FromSeconds(1)));
            Assert.Equal(0, actions.Count);
        });

    [Fact(Explicit = true)]
    public Task RunOverlayAsync_NavigationPage_DismissesOnBack() =>
        _ui.Run(async () =>
        {
            var manager = new NavigationManager();
            var actions = manager.CancellableActions;
            var window = _ui.ShowWindow(new Window());
            manager.AttachView(window);
            var page = new ViewNavigationWrapper(manager);
            using var binding = window.Bind(ContentControl.ContentProperty, new Binding(nameof(manager.CurrentView)) { Source = manager });
            page.Initialize(new FirstViewModel(), new ViewDefinition(typeof(UserControl), () => new UserControl()));
            page.Show(null);
            Dispatcher.UIThread.RunJobs();
            var dismissed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            var overlay = page.RunOverlayAsync(_ => dismissed.Task, () => dismissed.TrySetResult(true));
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            Assert.Equal(1, actions.Count);
            Assert.True(await manager.GoBackAsync());

            Assert.True(await overlay.WaitAsync(TimeSpan.FromSeconds(1)));
            Assert.Equal(0, actions.Count);
        });

    [Fact(Explicit = true)]
    public Task BackRequested_OwnedDialog_ConsumesBackBeforePoppingPage() =>
        _ui.Run(async () =>
        {
            var window = OpenNavigationWindow();
            var child = new SecondViewModel();
            var args = new RoutedEventArgs(TopLevel.BackRequestedEvent);
            var dismissed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            try
            {
                DialogService.Show(null, new FirstViewModel());
                DialogService.Show(null, child);
                var dialog = NavigationManager.CancellableActions.RunAsync(() => dismissed.Task, () => dismissed.SetResult(true));
                window.RaiseEvent(args);
                Dispatcher.UIThread.RunJobs();
                var result = await dialog.WaitAsync(TimeSpan.FromSeconds(1));
                Assert.True(args.Handled);
                Assert.True(result);
                Assert.Same(child, NavigationManager.CurrentViewModel);
            }
            finally
            {
                dismissed.TrySetResult(false);
            }
        });

    [Fact(Explicit = true)]
    public Task BackRequested_DialogInAnotherWindow_LeavesRootUnhandled() =>
        _ui.Run(async () =>
        {
            var window = OpenNavigationWindow();
            var other = _ui.ShowWindow(new());
            var otherNavigation = new NavigationManager();
            otherNavigation.AttachView(other);
            var args = new RoutedEventArgs(TopLevel.BackRequestedEvent);
            var dismissed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            Dispatcher.UIThread.RunJobs();
            var dialog = otherNavigation.CancellableActions.RunAsync(() => dismissed.Task, () => dismissed.TrySetResult(true));
            try
            {
                DialogService.Show(null, new FirstViewModel());
                window.RaiseEvent(args);
                Assert.False(args.Handled);
                Assert.False(NavigationManager.CanGoBack);
            }
            finally
            {
                dismissed.TrySetResult(false);
                await dialog;
            }
        });

    [Fact(Explicit = true)]
    public Task AttachView_Replaced_RetiresPreviousStack() =>
        _ui.Run(async () =>
        {
            var previous = NewNavigationWindow();
            var replacement = new Window();
            var owner = new FirstViewModel();
            NavigationManager.AttachView(previous);
            DialogService.Show(null, owner);
            var modal = DialogService.ShowDialogAsync(owner, new SecondViewModel());

            NavigationManager.AttachView(replacement);

            Assert.Empty(NavigationManager.History);
            Assert.Null(previous.DataContext);
            Assert.Null(NavigationManager.CurrentView);
            Assert.Same(NavigationManager, replacement.DataContext);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => modal.WaitAsync(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken));
        });

    [Fact(Explicit = true)]
    public Task AttachView_Replaced_StartsNewLifetime() =>
        _ui.Run(() =>
        {
            NavigationManager.AttachView(NewNavigationWindow());
            var previous = NavigationManager.LifetimeToken;
            var ready = NavigationManager.Ready;

            NavigationManager.AttachView(new Window());

            Assert.True(ready.IsCompletedSuccessfully);
            Assert.True(previous.IsCancellationRequested);
            Assert.False(NavigationManager.LifetimeToken.IsCancellationRequested);
            Assert.True(NavigationManager.Ready.IsCompletedSuccessfully);
        });

    [Fact(Explicit = true)]
    public Task Show_AfterDetach_ThrowsUntilAttached() =>
        _ui.Run(() =>
        {
            var model = new FirstViewModel();
            NavigationManager.AttachView(NewNavigationWindow());
            NavigationManager.DetachView();

            Assert.ThrowsAny<OperationCanceledException>(() => DialogService.Show(null, model));

            NavigationManager.AttachView(new Window());
            DialogService.Show(null, model);
            Assert.Same(model, NavigationManager.CurrentViewModel);
        });

    [Theory(Explicit = true)]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public Task HostClose_WithUserControlRoot_CancelsModal(bool waitForLoaded, bool unloadFirst) =>
        _ui.Run(async () =>
        {
            var root = new UserControl { Content = new NavigationPresenter() };
            var window = new Window
            {
                Content = root
            };
            var owner = new FirstViewModel();
            var navigation = NavigationManager;
            navigation.AttachView(root);
            _ui.ShowWindow(window);
            if (waitForLoaded)
            {
                Dispatcher.UIThread.RunJobs();
            }
            DialogService.Show(null, owner);
            var modal = DialogService.ShowDialogAsync(owner, new SecondViewModel());
            if (unloadFirst)
            {
                window.Content = null;
                Dispatcher.UIThread.RunJobs();
                Assert.False(root.IsLoaded);
                Assert.False(modal.IsCompleted);
            }

            window.Close();

            Assert.Empty(navigation.History);
            Assert.Empty(DialogManager.Navigations);
            Assert.Null(root.DataContext);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => modal.WaitAsync(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken));
        });

    [Theory(Explicit = true)]
    [InlineData(false)]
    [InlineData(true)]
    public Task Close_CoveredPageConfirmation_KeepsDialogsIndependent(bool closeModal) =>
        _ui.Run(async () =>
        {
            var navigation = NavigationManager;
            var definition = new ViewDefinition(typeof(FirstView), static () => new FirstView());
            var root = new FirstViewModel();
            var editor = new Mock<FirstViewModel>
            {
                CallBase = true
            };
            var modal = new SecondViewModel();
            var prompt = new ThirdViewModel();
            Task confirmation = null;
            editor.Setup(x => x.OnClosing(It.IsAny<CancelEventArgs>())).Callback<CancelEventArgs>(e => e.Cancel = true);
            editor.Setup(x => x.OnClosingAsync(It.IsAny<CancelEventArgs>()))
                .Returns(() => confirmation = navigation.ShowDialogAsync(prompt, definition, editor.Object));
            navigation.Show(root, definition);
            navigation.Show(editor.Object, definition);
            var shown = navigation.ShowDialogAsync(modal, definition, root);
            navigation.Close(editor.Object);
            Dispatcher.UIThread.RunJobs();
            Assert.Same(prompt, navigation.CurrentViewModel);

            if (closeModal)
            {
                navigation.Close(modal);
            }

            Assert.Equal(closeModal, shown.IsCompletedSuccessfully);
            Assert.False(confirmation.IsCompleted);
            Assert.Same(prompt, navigation.CurrentViewModel);
            Assert.True(await navigation.GoBackAsync());
            Assert.True(confirmation.IsCompletedSuccessfully);
            Assert.Same(closeModal ? editor.Object : modal, navigation.CurrentViewModel);
        });

    // Routes native Back events through an open navigation window.
    private Window OpenNavigationWindow()
    {
        var window = NewNavigationWindow();
        NavigationManager.AttachView(window);
        _ui.ShowWindow(window);
        Dispatcher.UIThread.RunJobs();
        return window;
    }
}
