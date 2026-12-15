namespace HanumanInstitute.MvvmDialogs.WinUI.Tests;

[Collection(nameof(WinUiCollection))]
[Trait("Category", "Integration")]
public class AttachmentTests(WinUiSession session)
{
    [Fact(Explicit = true)]
    public Task AttachView_SameWindow_DoesNotDuplicateShortcutsOrRestartLifetime() => session.RunAsync(() =>
    {
        var window = new Window();
        var navigation = new NavigationManager();
        try
        {
            navigation.AttachView(window);
            var layout = Assert.IsType<NavigationPresenter>(window.Content);
            var token = navigation.LifetimeToken;

            navigation.AttachView(window);

            Assert.Same(layout, window.Content);
            Assert.Equal(2, layout.KeyboardAccelerators.Count);
            Assert.Equal(token, navigation.LifetimeToken);
            Assert.False(token.IsCancellationRequested);
        }
        finally
        {
            window.Close();
        }
        return Task.CompletedTask;
    });

    [Fact(Explicit = true)]
    public Task AttachView_ReplacementWindow_DisconnectsPreviousLayout() => session.RunAsync(() =>
    {
        var old = new Window();
        var current = new Window();
        var navigation = new NavigationManager();
        var layout = new NavigationPresenter();
        var next = new NavigationPresenter();
        try
        {
            navigation.AttachView(old, layout);
            var page = new ViewNavigationWrapper(navigation);
            page.Initialize(new FakeDialogModel(), new ViewDefinition(typeof(Grid), () => new Grid()));
            navigation.Show(page, NavigationAction.Push);
            var host = Assert.IsType<Grid>(layout.Content);
            Assert.Contains(host.Children, slot => slot is ContentPresenter { Content: Grid });
            var token = navigation.LifetimeToken;

            navigation.AttachView(current, next);

            Assert.True(token.IsCancellationRequested);
            Assert.Empty(layout.KeyboardAccelerators);
            Assert.Null(layout.DataContext);
            Assert.All(host.Children, slot => Assert.Null(Assert.IsType<ContentPresenter>(slot).Content));
            Assert.Same(navigation, next.DataContext);
        }
        finally
        {
            old.Close();
            current.Close();
        }
        return Task.CompletedTask;
    });

    [Fact(Explicit = true)]
    public Task AttachView_InvalidLayout_LeavesNoAttachedWindowAndAllowsRetry() => session.RunAsync(() =>
    {
        var window = new Window();
        var navigation = new NavigationManager();
        try
        {
            Action attach = () => navigation.AttachView(window, new Grid());

            Assert.Throws<InvalidOperationException>(attach);
            Assert.False(navigation.IsAttached);
            Assert.Null(navigation.Window);
            navigation.AttachView(window, new NavigationPresenter());
            Assert.True(navigation.IsAttached);
            Assert.Same(window, navigation.Window);
        }
        finally
        {
            window.Close();
        }
        return Task.CompletedTask;
    });

    [Fact(Explicit = true)]
    public Task DetachView_LayoutReassigned_PreservesNewContextAndCustomShortcut() => session.RunAsync(() =>
    {
        var window = new Window();
        var layout = new NavigationPresenter();
        var shortcut = new Microsoft.UI.Xaml.Input.KeyboardAccelerator { Key = Windows.System.VirtualKey.F1 };
        layout.KeyboardAccelerators.Add(shortcut);
        var navigation = new NavigationManager();
        try
        {
            navigation.AttachView(window, layout);
            var replacement = new FakeDialogModel();
            layout.DataContext = replacement;

            navigation.DetachView();

            Assert.Same(replacement, layout.DataContext);
            Assert.Same(shortcut, Assert.Single(layout.KeyboardAccelerators));
            Assert.Null(navigation.Window);
        }
        finally
        {
            window.Close();
        }
        return Task.CompletedTask;
    });
}
