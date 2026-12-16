using IWindow = Microsoft.Maui.IWindow;

namespace HanumanInstitute.MvvmDialogs.Maui.Tests;

public class NavigationTests : IDisposable
{
    private DialogManager Manager { get; }
    private DialogService Service { get; }
    private FakeDialogModel Root { get; } = new();
    private Window Window { get; }
    private NavigationManager Navigation => Manager.Navigations[0];

    public NavigationTests()
    {
        var locator = new StrongViewLocator();
        locator.Register<FakeDialogModel, ContentView>();
        locator.Register<FakeConfirmingDialogModel, ContentView>();
        Manager = new(locator, dispatcher: Mock.Of<IDispatcher>());
        Service = new(Manager);
        Window = Manager.CreateWindow(Root);
        ((IWindow)Window).Created();
    }

    [Theory]
    [InlineData(NavigationViewCacheMode.NoCache, false)]
    [InlineData(NavigationViewCacheMode.StrongCache, true)]
    public async Task GoBackAsync_CacheChangedAfterCreation_UsesPageOverrideOnDeparture(
        NavigationViewCacheMode mode, bool retained)
    {
        Manager.DefaultViewCacheMode = retained ? NavigationViewCacheMode.NoCache : NavigationViewCacheMode.StrongCache;
        var original = Navigation.CurrentView!;
        PageNavigation.SetViewCacheMode(original, mode);
        await Service.ShowAsync(Root, new FakeDialogModel(), null, TestContext.Current.CancellationToken);

        var returned = await Navigation.GoBackAsync();

        Assert.True(returned);
        Assert.Same(Root, Navigation.CurrentView?.BindingContext);
        Assert.Equal(retained, ReferenceEquals(original, Navigation.CurrentView));
        Assert.Equal(1, Root.Loads);
    }

    [Fact]
    public async Task SendBackButtonPressed_ModalPage_DismissesAndRestoresOwner()
    {
        var child = new FakeDialogModel();
        var result = Service.ShowDialogAsync(Root, child);
        Assert.Same(child, Navigation.CurrentViewModel);

        var handled = Window.Page!.SendBackButtonPressed();

        Assert.True(handled);
        Assert.Null(await result.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Same(Root, Navigation.CurrentViewModel);
        Assert.Null(Service.GetNavigation(child));
    }

    [Fact]
    public async Task ShowDialogAsync_ModelRequestsClose_ReturnsResultAndReleasesPage()
    {
        var child = new FakeDialogModel();
        var result = Service.ShowDialogAsync(Root, child);
        Assert.Same(child, Navigation.CurrentViewModel);

        child.DialogResult = true;
        child.Close();

        Assert.True(await result.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Same(Root, Navigation.CurrentViewModel);
        Assert.Null(Service.GetNavigation(child));
    }

    [Fact]
    public async Task SendBackButtonPressed_DeclinedModal_StaysOpenUntilApproved()
    {
        var child = new FakeConfirmingDialogModel();
        var pending = Service.ShowDialogAsync(Root, child);

        Assert.False(await Navigation.GoBackAsync());

        Assert.Equal(1, child.Confirmations);
        Assert.False(pending.IsCompleted);
        Assert.Same(child, Navigation.CurrentViewModel);
        child.Approval = Task.FromResult(true);
        Assert.True(Window.Page!.SendBackButtonPressed());
        Assert.Null(await pending.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Equal(2, child.Confirmations);
        Assert.Equal(1, child.Closes);
        Assert.Same(Root, Navigation.CurrentViewModel);
    }

    [Fact]
    public async Task ShowDialogAsync_NestedModals_BackClosesOnlyTopPage()
    {
        var first = new FakeDialogModel { DialogResult = false };
        var second = new FakeDialogModel { DialogResult = true };
        var outer = Service.ShowDialogAsync(Root, first);
        var inner = Service.ShowDialogAsync(first, second);

        Assert.True(Window.Page!.SendBackButtonPressed());

        Assert.True(await inner.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Same(first, Navigation.CurrentView?.BindingContext);
        Assert.False(outer.IsCompleted);
        first.Close();
        Assert.False(await outer.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Same(Root, Assert.Single(Navigation.History));
    }

    [Fact]
    public async Task ShowAsync_ResetDuringModal_CancelsResultAndReleasesOldPages()
    {
        var modal = new FakeDialogModel();
        var replacement = new FakeDialogModel();
        var pending = Service.ShowDialogAsync(Root, modal);

        await Service.ShowAsync(modal, replacement, NavigationAction.Reset, TestContext.Current.CancellationToken);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending.WaitAsync(
            TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Null(Service.GetNavigation(Root));
        Assert.Null(Service.GetNavigation(modal));
        Assert.Same(replacement, Navigation.CurrentView?.BindingContext);
        Assert.False(Navigation.CanGoBack);
    }

    public void Dispose() => ((IWindow)Window).Destroying();
}
