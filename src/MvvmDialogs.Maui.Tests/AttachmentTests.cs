using FlowDirection = Microsoft.Maui.FlowDirection;
using IWindow = Microsoft.Maui.IWindow;

namespace HanumanInstitute.MvvmDialogs.Maui.Tests;

public class AttachmentTests
{
    private NavigationManager Navigation { get; } = new();

    [Fact]
    public void AttachView_ExistingPage_TransfersLayoutTitleAndDirection()
    {
        var layout = new NavigationPresenter();
        var page = new ContentPage { Content = layout, Title = "Editor", FlowDirection = FlowDirection.RightToLeft };
        var window = new Window(page);

        Navigation.AttachView(window);

        Assert.Null(page.Content);
        Assert.Same(Navigation.Page, window.Page);
        Assert.Equal("Editor", window.Page!.Title);
        Assert.Equal(FlowDirection.RightToLeft, window.Page.FlowDirection);
        Assert.Same(layout, Assert.IsAssignableFrom<ContentPage>(window.Page).Content);
        Assert.Same(Navigation, layout.BindingContext);
    }

    [Fact]
    public void AttachView_SameWindow_KeepsPageAndPendingReadiness()
    {
        var window = new Window();
        Navigation.AttachView(window);
        var page = Navigation.Page;
        var ready = Navigation.Ready;

        Navigation.AttachView(window);
        ((IWindow)window).Created();

        Assert.Same(page, window.Page);
        Assert.Same(ready, Navigation.Ready);
        Assert.True(ready.IsCompletedSuccessfully);
    }

    [Fact]
    public void AttachView_ReplacementWindow_IgnoresEventsFromPreviousWindow()
    {
        var old = new Window();
        Navigation.AttachView(old);
        var ready = Navigation.Ready;
        var lifetime = Navigation.LifetimeToken;
        var current = new Window();

        Navigation.AttachView(current);
        ((IWindow)old).Created();
        ((IWindow)old).Destroying();

        Assert.True(ready.IsCanceled);
        Assert.True(lifetime.IsCancellationRequested);
        Assert.False(Navigation.Ready.IsCompleted);
        Assert.Null(old.BindingContext);
        Assert.Same(current, Navigation.Window);
        ((IWindow)current).Created();
        Assert.True(Navigation.Ready.IsCompletedSuccessfully);
    }

    [Fact]
    public void SendBackButtonPressed_PreviousWindow_CannotPopReplacementPages()
    {
        var old = new Window();
        Navigation.AttachView(old);
        var previous = Navigation.Page;
        var current = new Window();
        Navigation.AttachView(current);
        var root = ShowPage();
        var child = ShowPage();

        previous.SendBackButtonPressed();

        Assert.Same(child, Navigation.CurrentViewModel);
        Assert.True(current.Page!.SendBackButtonPressed());
        Assert.Same(root, Navigation.CurrentViewModel);
    }

    [Fact]
    public void DetachView_CustomLayout_ReleasesBindingWithoutOverwritingNewOwner()
    {
        var original = new NavigationPresenter();
        Navigation.AttachView(new Window(), original);
        Navigation.DetachView();
        Assert.Null(original.BindingContext);
        var transition = new NullTransition();
        Navigation.PageTransition = transition;
        Assert.Null(original.PageTransition);

        var replacement = new object();
        Navigation.AttachView(new Window(), original);
        Assert.Same(transition, original.PageTransition);
        original.BindingContext = replacement;
        Navigation.DetachView();
        Assert.Same(replacement, original.BindingContext);
    }

    [Fact]
    public void DetachView_PageCloseAttachesReplacement_KeepsNewPresenter()
    {
        Navigation.AttachView(new Window());
        ShowPage();
        var next = new Window();
        var presenter = new NavigationPresenter();
        Navigation.CurrentPage!.Closed += (_, _) => Navigation.AttachView(next, presenter);

        Navigation.DetachView();

        var transition = new NullTransition();
        Navigation.PageTransition = transition;
        Assert.Same(next, Navigation.Window);
        Assert.Same(transition, presenter.PageTransition);
        Assert.False(Navigation.LifetimeToken.IsCancellationRequested);
    }

    private FakeDialogModel ShowPage()
    {
        var model = new FakeDialogModel();
        var page = new ViewNavigationWrapper(Navigation);
        page.Initialize(model, new ViewDefinition(typeof(ContentView), () => new ContentView()));
        Navigation.Show(page, NavigationAction.Push);
        return model;
    }
}
