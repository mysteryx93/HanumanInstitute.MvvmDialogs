using HanumanInstitute.MvvmDialogs.FileSystem;
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;
using HanumanInstitute.MvvmDialogs.Maui.Toolkit;
using IWindow = Microsoft.Maui.IWindow;

namespace HanumanInstitute.MvvmDialogs.Maui.Tests;

public class DialogFactoryTests
{
    [Fact]
    public async Task ShowSaveFileDialogAsync_ChainedPicker_WaitsForCreatedAndUsesOwningPage()
    {
        var picker = new Mock<IDialogFactory>();
        var factory = new DialogFactory(picker.Object).AddToolkit();
        var locator = new StrongViewLocator();
        locator.Register<FakeDialogModel, ContentView>();
        var manager = new DialogManager(locator, factory, dispatcher: Mock.Of<IDispatcher>());
        var owner = new FakeDialogModel();
        var window = (IWindow)manager.CreateWindow(owner);
        var settings = new SaveFileDialogSettings { SuggestedFileName = "draft.txt" };
        var file = Mock.Of<IDialogStorageFile>();
        var page = manager.FindViewByViewModel(owner);
        picker.Setup(x => x.ShowDialogAsync(page, settings)).ReturnsAsync(file);
        var pending = new DialogService(manager).ShowSaveFileDialogAsync(owner, settings);
        Assert.False(pending.IsCompleted);

        window.Created();

        using var result = await pending.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Same(file, result);
    }

    [Fact]
    public async Task ShowSaveFileDialogAsync_WindowDestroyedBeforeCreated_NeverInvokesPicker()
    {
        var picker = new Mock<IDialogFactory>();
        var locator = new StrongViewLocator();
        locator.Register<FakeDialogModel, ContentView>();
        var manager = new DialogManager(locator, new DialogFactory(picker.Object), dispatcher: Mock.Of<IDispatcher>());
        var owner = new FakeDialogModel();
        var window = (IWindow)manager.CreateWindow(owner);
        var pending = new DialogService(manager).ShowSaveFileDialogAsync(owner);

        window.Destroying();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending.WaitAsync(
            TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        picker.Verify(x => x.ShowDialogAsync(It.IsAny<IView>(), It.IsAny<SaveFileDialogSettings>()), Times.Never);
        Assert.Empty(manager.Navigations);
    }

    [Fact]
    public async Task ShowPopupAsync_UnmappedContent_ReleasesSlotForNextRequest()
    {
        var locator = new StrongViewLocator();
        locator.Register<FakeDialogModel, ContentView>();
        var manager = new DialogManager(locator, new DialogFactory().AddToolkit(), dispatcher: Mock.Of<IDispatcher>());
        var service = new DialogService(manager);
        var owner = new FakeDialogModel();
        var window = (IWindow)manager.CreateWindow(owner);
        window.Created();
        var child = new FakeConfirmingDialogModel();

        Func<Task> show = () => service.ShowPopupAsync(owner, child).WaitAsync(
            TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<TypeLoadException>(show);
        Assert.Null(manager.FindViewByViewModel(child));
        var failure = new InvalidOperationException("View creation failed.");
        locator.Register<FakeConfirmingDialogModel, ContentView>(() => throw failure);
        Assert.Same(failure, await Assert.ThrowsAsync<InvalidOperationException>(show));
        Assert.Null(manager.FindViewByViewModel(child));
        Assert.Same(owner, manager.GetMainWindow()?.ViewModel);
        window.Destroying();
    }

    [Fact]
    public async Task ShowDialogAsync_PopupLifetimeAlreadyCanceled_LeavesViewUnopened()
    {
        using var lifetime = new System.Threading.CancellationTokenSource();
        var popup = new ToolkitPopupView(new ContentPage(), null, lifetime.Token);
        popup.InitializeExisting(new FakeDialogModel(), new ContentView());
        var loads = 0;
        var closes = 0;
        popup.Loaded += (_, _) => loads++;
        popup.Closed += (_, _) => closes++;
        lifetime.Cancel();

        Func<Task> show = () => popup.ShowDialogAsync(Mock.Of<IView>());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(show);
        Assert.False(popup.IsVisible);
        Assert.Null(popup.Result);
        Assert.Equal(0, loads);
        Assert.Equal(0, closes);
    }

    [Fact]
    public void Close_PopupVetoed_RetriesOnceAndIgnoresRepeatedClose()
    {
        var popup = new ToolkitPopupView(new ContentPage(), null, TestContext.Current.CancellationToken);
        popup.InitializeExisting(new FakeDialogModel(), new ContentView());
        var requests = 0;
        popup.Closing += (_, args) => args.Cancel = ++requests == 1;

        popup.Close();
        popup.Close();
        popup.Close();

        Assert.Equal(2, requests);
    }

    [Fact]
    public async Task ShowPopupAsync_OutsideDismissal_ForwardsOptionsAndReturnsNull()
    {
        var manager = new Mock<IDialogManager>();
        var owner = new FakeDialogModel();
        var child = new FakeDialogModel { DialogResult = true };
        var options = new CommunityToolkit.Maui.PopupOptions { CanBeDismissedByTappingOutsideOfPopup = true };
        PopupSettings? request = null;
        manager.Setup(x => x.ShowFrameworkDialogAsync(owner, It.IsAny<PopupSettings>()))
            .Callback<System.ComponentModel.INotifyPropertyChanged?, PopupSettings>((_, settings) => request = settings)
            .ReturnsAsync((object?)null);

        var result = await new DialogService(manager.Object).ShowPopupAsync(owner, child, options);

        Assert.NotNull(request);
        Assert.Same(child, request.ViewModel);
        Assert.Same(options, request.Options);
        Assert.Null(result);
    }

    [Fact]
    public void Initialize_PopupContent_InheritsPopupModel()
    {
        var child = new FakeDialogModel();
        var view = new ContentView();
        var popup = new ToolkitPopupView(new ContentPage(), null, TestContext.Current.CancellationToken);

        popup.Initialize(child, new ViewDefinition(typeof(ContentView), () => view));

        Assert.Same(child, view.BindingContext);
        Assert.Same(child, popup.ViewModel);
    }
}
