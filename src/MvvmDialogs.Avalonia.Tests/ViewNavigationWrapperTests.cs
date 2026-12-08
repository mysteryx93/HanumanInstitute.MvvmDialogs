// ReSharper disable MemberCanBePrivate.Global

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

/// <summary>
/// Provides unit tests for the <see cref="ViewNavigationWrapper" /> class.
/// </summary>
public class ViewNavigationWrapperTests
{
    private FirstViewModel ViewModel { get; } = new();

    private ViewNavigationWrapper CreateView(FirstViewModel model, bool existing)
    {
        var result = new ViewNavigationWrapper(NavigationManager, DialogManager.ConfirmViewClosingAsync);
        if (existing)
        {
            result.InitializeExisting(model, new FirstView());
        }
        else
        {
            result.Initialize(model, new(typeof(FirstView), () => new FirstView()));
        }
        return result;
    }

    public DialogManager DialogManager => _dialogManager ??= new(
        new ViewLocatorBase
        {
            ForceSinglePageNavigation = true
        });
    private DialogManager _dialogManager;

    public INavigationManager NavigationManager => DialogManager.NavigationManager!;

    [Theory]
    [InlineData(null)]
    [InlineData("display text")]
    public void AsWrapper_UnsupportedDataContext_ReturnsNull(object dataContext)
    {
        var view = new FirstView
        {
            DataContext = dataContext
        };

        var wrapper = view.AsWrapper(NavigationManager, DialogManager.ConfirmViewClosingAsync);

        Assert.Null(wrapper);
    }

    [Fact]
    public void Show_CustomNavigationManager_UsesInterface()
    {
        var view = new FirstView();
        var navigation = new Mock<INavigationManager>();
        navigation.SetupGet(x => x.CurrentView).Returns(view);
        var definition = new ViewDefinition(typeof(FirstView), () => view);
        var wrapper = new ViewNavigationWrapper(navigation.Object, null);
        wrapper.Initialize(ViewModel, definition);

        wrapper.Show(null);

        navigation.Verify(x => x.Show(ViewModel, definition), Times.Once);
        Assert.Same(view, wrapper.RefObj);
    }

    [Fact]
    public void Present_LegacyNavigationManager_ShowsAndLoadsPage()
    {
        var view = new FirstView();
        var navigation = new LegacyNavigationManager(view);
        var wrapper = new ViewNavigationWrapper(navigation, null);
        wrapper.Initialize(ViewModel, new(typeof(FirstView), () => view));

        ((INavigationPresentation)wrapper).Show(new ShowOptions { History = NavigationHistoryAction.Push, CacheView = NavigationCacheMode.WeakCache });

        Assert.Same(ViewModel, navigation.Shown);
        Assert.Same(view, wrapper.RefObj);
        Assert.Equal(1, ViewModel.LoadedCount);
    }

    [Theory]
    [InlineData(NavigationHistoryAction.Replace, NavigationCacheMode.WeakCache)]
    [InlineData(NavigationHistoryAction.Reset, NavigationCacheMode.WeakCache)]
    [InlineData(NavigationHistoryAction.Push, NavigationCacheMode.NoCache)]
    [InlineData(NavigationHistoryAction.Push, NavigationCacheMode.StrongCache)]
    public void Present_LegacyNavigationManager_RejectsUnsupportedOptions(NavigationHistoryAction history, NavigationCacheMode cache)
    {
        var navigation = new LegacyNavigationManager(new FirstView());
        var wrapper = new ViewNavigationWrapper(navigation, null);
        wrapper.Initialize(ViewModel, new(typeof(FirstView), () => new FirstView()));
        var options = new ShowOptions { History = history, CacheView = cache };

        var act = () => ((INavigationPresentation)wrapper).Show(options);

        Assert.Throws<NotSupportedException>(act);
        Assert.Null(navigation.Shown);
    }

    [Fact]
    public async Task PresentAsync_LegacyNavigationManager_CancelledRequestDoesNotShow()
    {
        var navigation = new LegacyNavigationManager(new FirstView());
        var wrapper = new ViewNavigationWrapper(navigation, null);
        wrapper.Initialize(ViewModel, new(typeof(FirstView), () => new FirstView()));
        using var cancellation = new System.Threading.CancellationTokenSource();
        cancellation.Cancel();

        var act = () => ((INavigationPresentation)wrapper).ShowAsync(null, new ShowOptions(), cancellation.Token);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(act);
        Assert.Null(navigation.Shown);
    }

    [Fact]
    public async Task PresentAsync_CustomNavigationManager_ForwardsOptionsAndToken()
    {
        var view = new FirstView();
        var navigation = new Mock<INavigationManager>();
        navigation.SetupGet(x => x.CurrentView).Returns(view);
        var wrapper = new ViewNavigationWrapper(navigation.Object, null);
        var definition = new ViewDefinition(typeof(FirstView), () => view);
        wrapper.Initialize(ViewModel, definition);
        var options = new ShowOptions { History = NavigationHistoryAction.Replace };
        using var cancellation = new System.Threading.CancellationTokenSource();
        navigation.Setup(x => x.ShowAsync(wrapper, definition, null, options, cancellation.Token)).Returns(Task.CompletedTask);

        await ((INavigationPresentation)wrapper).ShowAsync(null, options, cancellation.Token);

        navigation.Verify(x => x.ShowAsync(wrapper, definition, null, options, cancellation.Token), Times.Once);
        Assert.Same(view, wrapper.RefObj);
    }

    private class LegacyNavigationManager(UserControl view) : INavigationManager
    {
        public INotifyPropertyChanged Shown { get; private set; }
        public IReadOnlyList<INotifyPropertyChanged> History => [];
        public UserControl CurrentView { get; set; } = view;
        public INotifyPropertyChanged CurrentViewModel => Shown;
        public void Launch(Control customNavigationRoot = null) { }
        public UserControl GetViewForViewModel(INotifyPropertyChanged viewModel) => CurrentView;
        public void Show(INotifyPropertyChanged viewModel, ViewDefinition viewDef) => Shown = viewModel;
        public Task ShowDialogAsync(INotifyPropertyChanged viewModel, ViewDefinition viewDef, INotifyPropertyChanged ownerViewModel) => Task.CompletedTask;
        public void Close(INotifyPropertyChanged viewModel) { }
        public bool Activate(INotifyPropertyChanged viewModel) => false;
    }

    [Fact]
    public async Task ShowDialogAsync_CustomNavigationManager_UsesInterface()
    {
        var view = new FirstView();
        var owner = CreateView(new FirstViewModel(), existing: true);
        var navigation = new Mock<INavigationManager>();
        navigation.SetupGet(x => x.CurrentView).Returns(view);
        var definition = new ViewDefinition(typeof(FirstView), () => view);
        var wrapper = new ViewNavigationWrapper(navigation.Object, null);
        wrapper.Initialize(ViewModel, definition);
        navigation.Setup(x => x.ShowDialogAsync(ViewModel, definition, owner.ViewModel)).Returns(Task.CompletedTask);

        await wrapper.ShowDialogAsync(owner);

        navigation.Verify(x => x.ShowDialogAsync(ViewModel, definition, owner.ViewModel), Times.Once);
        Assert.Same(view, wrapper.RefObj);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Initialize_WithModel_PreservesSuppliedViewOrDefersCreation(bool existing)
    {
        var view = existing ? new FirstView() : null;
        var wrapper = new ViewNavigationWrapper(Mock.Of<INavigationManager>(), null);
        var creations = 0;
        var definition = new ViewDefinition(
            typeof(FirstView),
            () =>
            {
                creations++;
                return new FirstView();
            });

        if (existing)
        {
            wrapper.InitializeExisting(ViewModel, view);
        }
        else
        {
            wrapper.Initialize(ViewModel, definition);
        }

        Assert.Same(ViewModel, wrapper.ViewModel);
        Assert.True(wrapper.IsEnabled);
        Assert.False(wrapper.IsVisible);
        Assert.Same(view, wrapper.Ref);
        Assert.Same(view, wrapper.RefObj);
        Assert.Equal(0, creations);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Show_NoOwner_RefSetAndEnabledVisible(bool existing)
    {
        var view = CreateView(ViewModel, existing);

        var loaded = 0;
        view.Loaded += (_, _) => loaded++;
        view.Show(null);

        Assert.NotNull(view.Ref);
        Assert.True(view.IsEnabled);
        Assert.True(view.IsVisible);
        Assert.Equal(1, ViewModel.LoadedCount);
        Assert.Equal(1, loaded);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ShowDialog_WithOwner_RefSetAndEnabledVisible(bool existing)
    {
        var owner = new ViewNavigationWrapper(NavigationManager, DialogManager.ConfirmViewClosingAsync);
        owner.Initialize(new FirstViewModel(), new(typeof(FirstView), () => new FirstView()));
        var view = CreateView(ViewModel, existing);

        owner.Show(null);
        _ = view.ShowDialogAsync(owner);

        Assert.NotNull(view.Ref);
        Assert.True(view.IsEnabled);
        Assert.True(view.IsVisible);
        Assert.Equal(1, ViewModel.LoadedCount);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Show_Close_ClosingAndClosedRaised(bool existing)
    {
        var view = CreateView(ViewModel, existing);

        var closed = 0;
        view.Closed += (_, _) => closed++;
        view.Show(null);
        view.Close();

        Assert.Equal(1, ViewModel.ClosingCount);
        Assert.Equal(1, ViewModel.ClosedCount);
        Assert.Equal(1, closed);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Activate_NotFound_DoNotShow(bool existing)
    {
        var view = CreateView(ViewModel, existing);

        view.Activate();

        Assert.Null(NavigationManager.CurrentView);
        Assert.Equal(0, ViewModel.LoadedCount);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Activate_FromHistory_RaisesViewEventWithoutReloadingModel(bool existing)
    {
        var view1 = CreateView(ViewModel, existing);
        var view2 = CreateView(new FirstViewModel(), existing);
        var loaded = 0;
        view1.Loaded += (_, _) => loaded++;

        view1.Show(null);
        view2.Show(view1);
        view1.Activate();

        Assert.Equal(view1.Ref, NavigationManager.CurrentView);
        Assert.Equal(2, loaded);
        Assert.Equal(1, ViewModel.LoadedCount);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Activate_AlreadyVisible_DoNotRaiseLoaded(bool existing)
    {
        var view = CreateView(ViewModel, existing);
        view.Show(null);

        view.Activate();

        Assert.Equal(view.Ref, NavigationManager.CurrentView);
        Assert.Equal(1, ViewModel.LoadedCount);
    }
}
