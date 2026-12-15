using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.VisualTree;
using DialogHostAvalonia;
using FluentAvalonia.Styling;
using HanumanInstitute.MvvmDialogs.Avalonia.DialogHost;
using HanumanInstitute.MvvmDialogs.Avalonia.Fluent;
using HanumanInstitute.MvvmDialogs.Avalonia.MessageBox;
using static HanumanInstitute.MvvmDialogs.Avalonia.Tests.NavigationLayouts;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

[Trait("Category", "Integration")]
public class NavigationOverlayTests : IAsyncDisposable
{
    private readonly HeadlessSession _ui = new();

    /// <summary>
    /// Releases the dispatcher session owned by this test instance.
    /// </summary>
    public ValueTask DisposeAsync() => _ui.DisposeAsync();

    private static readonly TimeSpan s_testTimeout = TimeSpan.FromSeconds(3);

    [Fact(Explicit = true)]
    public Task GoBackAsync_CoveredEditorOpensPopup_DismissesPromptBeforePage() =>
        _ui.Run(async () =>
        {
            var navigationHost = OpenHost(CreatePopupFactory());
            var manager = navigationHost.Manager;
            var owner = navigationHost.Owner;
            var navigation = manager.Navigations[0];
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

    [Theory(Explicit = true)]
    [InlineData(false)]
    [InlineData(true)]
    public Task InlineDialog_ManagedContentIsBound_PreservesUpdates(bool dialogHost) =>
        _ui.Run(async () =>
        {
            var navigationHost = OpenHost(dialogHost ? new DialogHostDialogFactory() : CreatePopupFactory());
            var manager = navigationHost.Manager;
            var owner = navigationHost.Owner;
            var view = manager.Navigations[0].CurrentView;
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
            Assert.True(await manager.Navigations[0].GoBackAsync());
            await prompt.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);
            Assert.Equal("updated", source.Content);
            Assert.Equal("updated", view.Content);
        });

    [Fact(Explicit = true)]
    public Task DialogHost_AutomaticSurface_UsesOwnersDataTemplate() =>
        _ui.Run(async () =>
        {
            var navigationHost = OpenHost(new DialogHostDialogFactory());
            var manager = navigationHost.Manager;
            var window = navigationHost.Window;
            var owner = navigationHost.Owner;
            var navigation = manager.Navigations[0];
            navigation.CurrentView.DataTemplates.Add(
                new FuncDataTemplate<SecondViewModel>((_, _) => new TextBlock
                {
                    Text = "Page-local template"
                }));
            var prompt = manager.ShowFrameworkDialogAsync(owner, new DialogHostSettings(new SecondViewModel()));
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();

            Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), x => x.Text == "Page-local template");
            Assert.True(await navigation.GoBackAsync());
            await prompt.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);
        });

    [Fact(Explicit = true)]
    public Task DialogHost_WhenReopenedWithoutOverlay_ClearsPreviousResult() =>
        _ui.Run(async () =>
        {
            var navigationHost = OpenHost(new DialogHostDialogFactory());
            var manager = navigationHost.Manager;
            var host = new DialogHostAvalonia.DialogHost();
            manager.Navigations[0].CurrentView.Content = host;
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

    [Fact(Explicit = true)]
    public Task Popups_WhenOwnerDetaches_RestoreOriginalContent() =>
        _ui.Run(async () =>
        {
            var navigationHost = OpenHost(CreatePopupFactory());
            var manager = navigationHost.Manager;
            var owner = navigationHost.Owner;
            manager.AllowConcurrentDialogs = true;
            var navigation = manager.Navigations[0];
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

    [Fact(Explicit = true)]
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
            var navigation = new DetachedPresenterNavigation();
            navigation.AttachView(window);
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

            Assert.True(navigation.CancellableActions.CancelLast());
            await second.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);
            Assert.False(first.IsCompleted);
            Assert.Equal("updated", window.Content);

            window.Close();
            await first.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);
            Assert.False(navigation.CancellableActions.CancelLast());
            Assert.Equal("updated", window.Content);
        });

    [Theory(Explicit = true)]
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

    [Fact(Explicit = true)]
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
            var navigation = manager.Navigations[0];

            Dispatcher.UIThread.RunJobs();
            Assert.True(await navigation.GoBackAsync());
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                first.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken));
            await next.Loaded.Task.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);
            Assert.True(await navigation.GoBackAsync());
            await second.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);
        });

    [Fact(Explicit = true)]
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

            var navigation = manager.Navigations[0];

            navigation.Close(owner);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken));
            // The overlay leaves the list once its dismissal finishes.
            var released = new TaskCompletionSource<bool>();
            navigation.CancellableActions.Changed += (_, _) =>
            {
                if (!navigation.CancellableActions.Any)
                {
                    released.TrySetResult(true);
                }
            };
            if (!navigation.CancellableActions.Any)
            {
                released.TrySetResult(true);
            }
            await released.Task.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);
            Assert.False(navigation.CanGoBack);
            Assert.Equal(0, content.ClosingRaised);
        });

    [Theory(Explicit = true)]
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
            var closed = await manager.Navigations[0].GoBackAsync();
            await second.WaitAsync(s_testTimeout, TestContext.Current.CancellationToken);

            Assert.Equal("Load callback failed.", failure.Message);
            Assert.True(closed);
            Assert.False(manager.Navigations[0].CanGoBack);
        });

    [Fact(Explicit = true)]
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
            manager.Navigations[0].CurrentView.Content = host;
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

    // A navigation whose presenter is outside the window's content, which stays free for the test's binding.
    private class DetachedPresenterNavigation : NavigationManager
    {
        protected override NavigationPresenter FindPresenter(Control view) => new();
    }

    // Present a real navigation page so overlay attachment and detachment use the bound host.
    private NavigationHost OpenHost(IDialogFactory factory)
    {
        Application.Current.Styles.Add(new FluentAvaloniaTheme());
        Application.Current.Styles.Add(new DialogHostStyles());
        var window = NewNavigationWindow();
        var manager = new DialogManager(
            LayoutLocator(window),
            factory);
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