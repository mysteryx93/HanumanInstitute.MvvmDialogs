// ReSharper disable MemberCanBePrivate.Global

using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using DialogHostAvalonia;
using FluentAvalonia.Styling;
using HanumanInstitute.MvvmDialogs.Avalonia.DialogHost;
using HanumanInstitute.MvvmDialogs.Avalonia.Fluent;
using HanumanInstitute.MvvmDialogs.Avalonia.MessageBox;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

public class NavigationHostTests : IAsyncDisposable
{
    private readonly HeadlessSession _ui = new();

    /// <summary>
    /// Releases the dispatcher session owned by this test instance.
    /// </summary>
    public ValueTask DisposeAsync() => _ui.DisposeAsync();

    public IDialogService DialogService => field ??= new DialogService(DialogManager);

    public DialogManager DialogManager => field ??= new(
        new ViewLocatorBase
        {
            ForceSinglePageNavigation = true
        });

    public INavigationManager NavigationManager => DialogManager.NavigationManager!;

    [Fact]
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

    [Fact]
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

    [Fact]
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

    [Fact]
    public Task BackRequested_OwnedDialog_ConsumesBackBeforePoppingPage() =>
        _ui.Run(async () =>
        {
            var window = OpenNavigationWindow();
            var child = new SecondViewModel();
            var args = new RoutedEventArgs(TopLevel.BackRequestedEvent);
            var dismissed = new TaskCompletionSource<bool>();
            try
            {
                DialogService.Show(null, new FirstViewModel());
                DialogService.Show(null, child);
                var dialog = CancellableActions.RunAsync(() => dismissed.Task, () => dismissed.SetResult(true), window);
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

    [Fact]
    public Task BackRequested_DialogInAnotherWindow_LeavesRootUnhandled() =>
        _ui.Run(async () =>
        {
            var window = OpenNavigationWindow();
            var other = _ui.ShowWindow(new());
            var args = new RoutedEventArgs(TopLevel.BackRequestedEvent);
            var dismissed = new TaskCompletionSource<bool>();
            Dispatcher.UIThread.RunJobs();
            var dialog = CancellableActions.RunAsync(() => dismissed.Task, () => dismissed.TrySetResult(true), other);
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

    [Fact]
    public Task Launch_RootReplaced_RetiresPreviousStack() =>
        _ui.Run(async () =>
        {
            var previous = new NavigationRootWindow();
            var replacement = new Window();
            var owner = new FirstViewModel();
            NavigationManager.Launch(previous);
            DialogService.Show(null, owner);
            var modal = DialogService.ShowDialogAsync(owner, new SecondViewModel());

            NavigationManager.Launch(replacement);

            Assert.Empty(NavigationManager.History);
            Assert.Null(previous.DataContext);
            Assert.Null(NavigationManager.CurrentView);
            Assert.Same(NavigationManager, replacement.DataContext);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => modal.WaitAsync(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken));
        });

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public Task HostClose_WithUserControlRoot_CancelsModal(bool waitForLoaded, bool unloadFirst) =>
        _ui.Run(async () =>
        {
            var root = new NavigationRoot();
            var window = new Window
            {
                Content = root
            };
            var owner = new FirstViewModel();
            NavigationManager.Launch(root);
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

            Assert.Empty(NavigationManager.History);
            Assert.Null(root.DataContext);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => modal.WaitAsync(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken));
        });

    [Fact]
    public Task CanGoBack_ActionRegisteredOnRoot_NotifiesBinding() =>
        _ui.Run(async () =>
        {
            var manager = (NavigationManager)NavigationManager;
            DialogService.Show(null, new FirstViewModel());
            var owner = manager.CurrentView;
            var dismissed = new TaskCompletionSource<bool>();
            var states = new List<bool>();
            manager.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(manager.CanGoBack))
                {
                    states.Add(manager.CanGoBack);
                }
            };

            var dialog = CancellableActions.RunAsync(() => dismissed.Task, () => dismissed.SetResult(true), owner);

            try
            {
                Assert.Equal(
                    new[]
                    {
                        true
                    },
                    states);
            }
            finally
            {
                dismissed.TrySetResult(true);
                await dialog;
            }
            Assert.Equal(
                new[]
                {
                    true, false
                },
                states);
        });

    [Theory]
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

    [Fact]
    public Task GoBackAsync_CoveredEditorOpensPopup_DismissesPromptBeforePage() =>
        _ui.Run(async () =>
        {
            var navigationHost = OpenHost(CreatePopupFactory());
            var manager = navigationHost.Manager;
            var owner = navigationHost.Owner;
            var navigation = manager.NavigationManager;
            var editor = new ConfirmCloseEditor(manager);
            navigation.Show(editor, new(typeof(FirstView), static () => new FirstView()));
            var modal = new SecondViewModel();
            var shown = manager.ShowDialogAsync(owner, modal);

            var close = navigation.GoBackAsync();
            Dispatcher.UIThread.RunJobs();
            var dismissed = await navigation.GoBackAsync();

            Assert.True(dismissed);
            Assert.False(await close.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken));
            Assert.False(shown.IsCompleted);
            Assert.Same(modal, navigation.CurrentViewModel);
        });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task InlineDialog_ManagedContentIsBound_PreservesUpdates(bool dialogHost) =>
        _ui.Run(async () =>
        {
            var navigationHost = OpenHost(dialogHost ? new DialogHostDialogFactory() : CreatePopupFactory());
            var manager = navigationHost.Manager;
            var owner = navigationHost.Owner;
            var view = manager.NavigationManager.CurrentView;
            var source = new ContentControl
            {
                Content = "original"
            };
            using var binding = view.Bind(
                ContentControl.ContentProperty,
                new Binding(nameof(ContentControl.Content))
                {
                    Source = source,
                    Mode = BindingMode.TwoWay
                });
            var prompt = dialogHost
                ? manager.ShowFrameworkDialogAsync(owner, new DialogHostSettings("Confirm?"))
                : manager.ShowFrameworkDialogAsync(
                    owner,
                    new MessageBoxSettings
                    {
                        Content = "Confirm?"
                    });
            Dispatcher.UIThread.RunJobs();

            Assert.False(prompt.IsCompleted);
            Assert.Equal("original", source.Content);
            source.Content = "updated";
            Assert.True(await manager.NavigationManager.GoBackAsync());
            await prompt.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);
            Assert.Equal("updated", source.Content);
            Assert.Equal("updated", view.Content);
        });

    [Fact]
    public Task DialogHost_AutomaticSurface_UsesOwnersDataTemplate() =>
        _ui.Run(async () =>
        {
            var navigationHost = OpenHost(new DialogHostDialogFactory());
            var manager = navigationHost.Manager;
            var window = navigationHost.Window;
            var owner = navigationHost.Owner;
            var navigation = manager.NavigationManager;
            navigation.CurrentView.DataTemplates.Add(
                new FuncDataTemplate<SecondViewModel>((_, _) => new TextBlock
                {
                    Text = "Page-local template"
                }));
            var prompt = manager.ShowFrameworkDialogAsync(owner, new DialogHostSettings(new SecondViewModel()));
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "Page-local template");
            Assert.True(await navigation.GoBackAsync());
            await prompt.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);
        });

    [Fact]
    public Task DialogHost_WhenReopenedWithoutOverlay_ClearsPreviousResult() =>
        _ui.Run(async () =>
        {
            var navigationHost = OpenHost(new DialogHostDialogFactory());
            var manager = navigationHost.Manager;
            var host = new DialogHostAvalonia.DialogHost();
            manager.NavigationManager.CurrentView.Content = host;
            var owner = manager.FindViewByViewModel(navigationHost.Owner);
            var view = new DialogHostView(new DialogHostSettings("Confirm?"));
            var detachedOwner = new ViewWrapper();
            detachedOwner.InitializeExisting(navigationHost.Owner, new Window());
            object resultOnClose = null;
            view.Closed += (_, _) => resultOnClose = view.DialogResult;

            Assert.False(view.IsVisible);
            var shown = view.ShowDialogAsync(owner);
            Dispatcher.UIThread.RunJobs();
            Assert.True(view.IsVisible);
            host.CurrentSession.Close("accepted");
            await shown.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);
            Assert.False(view.IsVisible);
            Assert.Equal("accepted", resultOnClose);
            Assert.Equal("accepted", view.DialogResult);

            await view.ShowDialogAsync(detachedOwner).WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);

            Assert.Null(view.DialogResult);
            Assert.False(view.IsVisible);
        });

    [Fact]
    public Task Popups_WhenOwnerDetaches_RestoreOriginalContent() =>
        _ui.Run(async () =>
        {
            var navigationHost = OpenHost(CreatePopupFactory());
            var manager = navigationHost.Manager;
            var owner = navigationHost.Owner;
            manager.AllowConcurrentDialogs = true;
            var navigation = manager.NavigationManager;
            var page = navigation.CurrentView;
            var original = new TextBlock
            {
                Text = "Owner content"
            };
            page.Content = original;
            var first = manager.ShowFrameworkDialogAsync(
                owner,
                new MessageBoxSettings
                {
                    Content = "First"
                });
            var second = manager.ShowFrameworkDialogAsync(
                owner,
                new MessageBoxSettings
                {
                    Content = "Second"
                });
            Assert.False(first.IsCompleted);
            Assert.False(second.IsCompleted);

            manager.Show(null, new SecondViewModel());
            await Task.WhenAll(first, second).WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);
            Assert.True(await navigation.GoBackAsync());

            Assert.Same(original, navigation.CurrentView.Content);
        });

    [Fact]
    public Task WindowPopups_BackThenWindowClose_DismissInOrderAndPreserveBinding() =>
        _ui.Run(async () =>
        {
            Application.Current.Styles.Add(new FluentAvaloniaTheme());
            var window = new Window();
            var source = new ContentControl
            {
                Content = "original"
            };
            using var binding = window.Bind(
                ContentControl.ContentProperty,
                new Binding(nameof(ContentControl.Content))
                {
                    Source = source,
                    Mode = BindingMode.TwoWay
                });
            var factory = CreatePopupFactory();
            _ui.ShowWindow(window);
            var owner = window.AsWrapper();
            var first = factory.ShowDialogAsync(
                owner,
                new MessageBoxSettings
                {
                    Content = "First"
                });
            var second = factory.ShowDialogAsync(
                owner,
                new MessageBoxSettings
                {
                    Content = "Second"
                });
            source.Content = "updated";

            Assert.True(CancellableActions.CancelLast(window));
            await second.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);
            Assert.False(first.IsCompleted);
            Assert.Equal("updated", window.Content);

            window.Close();
            await first.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);
            Assert.False(CancellableActions.CancelLast(window));
            Assert.Equal("updated", window.Content);
        });

    /// <summary>
    /// Checks the shared message-box default after Fluent handles Enter.
    /// </summary>
    [Theory]
    [InlineData(MessageBoxButton.YesNo, false, null)]
    [InlineData(MessageBoxButton.OkCancel, null, null)]
    [InlineData(MessageBoxButton.YesNoCancel, false, null)]
    [InlineData(MessageBoxButton.YesNoCancel, null, null)]
    [InlineData(MessageBoxButton.Ok, true, MessageBoxButton.YesNo)]
    public Task ContentDialogMessageBox_Enter_ReturnsConfiguredDefault(MessageBoxButton buttons, bool? expected, MessageBoxButton? updatedButtons) =>
        _ui.Run(async () =>
        {
            var navigationHost = OpenHost(new FluentDialogFactory(FluentMessageBoxType.ContentDialog));
            var manager = navigationHost.Manager;
            var window = navigationHost.Window;
            var owner = navigationHost.Owner;
            var settings = new MessageBoxSettings
            {
                Content = "Keep this draft?",
                Button = buttons,
                DefaultValue = expected
            };
            var pending = manager.ShowFrameworkDialogAsync(owner, settings);

            Dispatcher.UIThread.RunJobs();
            settings.Button = updatedButtons ?? buttons;
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            var result = await pending.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);

            Assert.Equal(expected, result);
        });

    [Fact]
    public Task ContentDialog_WhenClosedCallbackThrows_NextDialogOpens() =>
        _ui.Run(async () =>
        {
            var navigationHost = OpenHost(new FluentDialogFactory());
            var manager = navigationHost.Manager;
            var owner = navigationHost.Owner;
            var first = manager.ShowFrameworkDialogAsync(
                owner,
                new ContentDialogSettings(new ThrowingCloseViewModel())
                {
                    CloseButtonText = "OK"
                });
            var next = new SignalOnLoaded();
            var second = manager.ShowFrameworkDialogAsync(
                owner,
                new ContentDialogSettings(next)
                {
                    CloseButtonText = "OK"
                });
            var navigation = manager.NavigationManager;

            Dispatcher.UIThread.RunJobs();
            Assert.True(await navigation.GoBackAsync());
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                first.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken));
            await next.Loaded.Task.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);
            Assert.True(await navigation.GoBackAsync());
            await second.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);
        });

    [Fact]
    public Task TaskDialog_WhenOwnerDetaches_ReleasesBackRegistration() =>
        _ui.Run(async () =>
        {
            var navigationHost = OpenHost(new FluentDialogFactory());
            var manager = navigationHost.Manager;
            var owner = navigationHost.Owner;
            var content = new SecondViewModel
            {
                ClosingCancel = true
            };
            var pending = manager.ShowFrameworkDialogAsync(owner, new TaskDialogSettings(content));
            Dispatcher.UIThread.RunJobs();
            Assert.False(pending.IsCompleted);

            manager.NavigationManager.Close(owner);

            await pending.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);
            Assert.False(manager.NavigationManager.CanGoBack);
            Assert.Equal(0, content.ClosingRaised);
        });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task FluentDialog_WhenLoadCallbackThrows_NextDialogOpens(bool taskDialog) =>
        _ui.Run(async () =>
        {
            var navigationHost = OpenHost(new FluentDialogFactory());
            var manager = navigationHost.Manager;
            var owner = navigationHost.Owner;
            var content = new ThrowOnLoaded();
            var next = new SignalOnLoaded();
            var first = taskDialog
                ? manager.ShowFrameworkDialogAsync(owner, new TaskDialogSettings(content))
                : manager.ShowFrameworkDialogAsync(
                    owner,
                    new ContentDialogSettings(content)
                    {
                        CloseButtonText = "OK"
                    });

            var second = manager.ShowFrameworkDialogAsync(
                owner,
                new ContentDialogSettings(next)
                {
                    CloseButtonText = "OK"
                });
            var failure = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                first.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken));
            await next.Loaded.Task.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);
            var closed = await manager.NavigationManager.GoBackAsync();
            await second.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);

            Assert.Equal("Load callback failed.", failure.Message);
            Assert.True(closed);
            Assert.False(manager.NavigationManager.CanGoBack);
        });

    [Fact]
    public Task DialogHost_WhenLoadAndCancellableCloseThrow_LeavesExistingDialogOpen() =>
        _ui.Run(async () =>
        {
            var navigationHost = OpenHost(new DialogHostDialogFactory());
            var manager = navigationHost.Manager;
            var owner = navigationHost.Owner;
            manager.AllowConcurrentDialogs = true;
            var host = new DialogHostAvalonia.DialogHost
            {
                IsMultipleDialogsEnabled = true
            };
            manager.NavigationManager.CurrentView.Content = host;
            host.DialogClosing += FailCancellableClose;
            var existing = manager.ShowFrameworkDialogAsync(owner, new DialogHostSettings("Existing"));
            var existingSession = host.CurrentSession;

            var first = manager.ShowFrameworkDialogAsync(owner, new DialogHostSettings(new ThrowOnLoaded()));
            var act = () => first.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);

            var failure = await Assert.ThrowsAsync<AggregateException>(act);
            Assert.Equal(2, failure.InnerExceptions.Count);
            Assert.False(existing.IsCompleted);
            existingSession.Close();
            await existing.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);

            static void FailCancellableClose(object sender, DialogClosingEventArgs e)
            {
                if (e.CanBeCancelled && e.Session.Content is ThrowOnLoaded)
                {
                    throw new InvalidOperationException("Close callback failed.");
                }
            }
        });

    private static readonly TimeSpan s_testTimeout = TimeSpan.FromSeconds(3);

    // Routes native Back events through an open navigation window.
    private Window OpenNavigationWindow()
    {
        var window = new NavigationRootWindow();
        NavigationManager.Launch(window);
        _ui.ShowWindow(window);
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    // Present a real navigation page so overlay attachment and detachment use the bound host.
    private NavigationHost OpenHost(IDialogFactory factory)
    {
        Application.Current.Styles.Add(new FluentAvaloniaTheme());
        Application.Current.Styles.Add(new DialogHostStyles());
        var window = new NavigationRootWindow();
        var manager = new DialogManager(
            new ViewLocatorBase
            {
                ForceSinglePageNavigation = true
            },
            factory,
            customNavigationRoot: window);
        _ui.ShowWindow(window);
        var owner = new FirstViewModel();
        manager.Show(null, owner);
        Dispatcher.UIThread.RunJobs();
        return new(manager, window, owner);
    }

    private record NavigationHost(DialogManager Manager, Window Window, FirstViewModel Owner);

    // Use the popup mode that participates in Back navigation.
    private static MessageBoxDialogFactory CreatePopupFactory() => new()
    {
        Mode = MessageBoxMode.Popup
    };

    private class ConfirmCloseEditor(DialogManager manager) : FirstViewModel
    {
        public override void OnClosing(CancelEventArgs e) => e.Cancel = true;

        public override async Task OnClosingAsync(CancelEventArgs e)
        {
            var answer = await manager.ShowFrameworkDialogAsync(
                this,
                new MessageBoxSettings
                {
                    Content = "Discard edits?",
                    Button = MessageBoxButton.YesNoCancel
                });
            e.Cancel = answer is not true;
        }
    }

    private class ThrowOnLoaded : FirstViewModel
    {
        public override void OnLoaded() => throw new InvalidOperationException("Load callback failed.");
    }

    private class SignalOnLoaded : FirstViewModel
    {
        public TaskCompletionSource Loaded { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override void OnLoaded() => Loaded.TrySetResult();
    }
}
