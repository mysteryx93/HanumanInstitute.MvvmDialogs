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
        var result = new ViewNavigationWrapper(NavigationManager);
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

    public NavigationManager NavigationManager => DialogManager.Navigations[0];

    [Theory]
    [InlineData(null)]
    [InlineData("display text")]
    public void AsWrapper_UnsupportedDataContext_ReturnsNull(object dataContext)
    {
        var view = new FirstView
        {
            DataContext = dataContext
        };

        var wrapper = view.AsWrapper(NavigationManager);

        Assert.Null(wrapper);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Initialize_WithModel_PreservesSuppliedViewOrDefersCreation(bool existing)
    {
        var view = existing ? new FirstView() : null;
        var wrapper = new ViewNavigationWrapper(new NavigationManager());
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
        var owner = CreateView(new FirstViewModel(), existing: false);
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

        var activated = view.Activate();

        Assert.False(activated);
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

        var activated = view1.Activate();

        Assert.True(activated);
        Assert.Same(view1.Ref, NavigationManager.CurrentView);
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
        var reloaded = false;
        view.Loaded += (_, _) => reloaded = true;

        view.Activate();

        Assert.False(reloaded);
        Assert.Same(view.Ref, NavigationManager.CurrentView);
        Assert.Equal(1, ViewModel.LoadedCount);
    }
}