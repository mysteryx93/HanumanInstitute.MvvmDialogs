using HanumanInstitute.MvvmDialogs.Avalonia.Tests.Localized;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

/// <summary>
/// Verifies convention mappings compiled from the test project's view declarations.
/// </summary>
public class GeneratedViewLocatorTests
{
    [Fact]
    public void Locate_ConventionModel_ReturnsDesktopWindow()
    {
        var locator = new GeneratedViewLocator();
        var model = new FirstViewModel();

        var definition = locator.Locate(model);

        Assert.Equal(typeof(FirstWindow), definition.ViewType);
    }

    [Fact]
    public void Locate_SinglePageNavigation_ReturnsNavigationView()
    {
        var locator = new GeneratedViewLocator
        {
            ForceSinglePageNavigation = true
        };
        var model = new FirstViewModel();

        var definition = locator.Locate(model);

        Assert.Equal(typeof(FirstView), definition.ViewType);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void Match_ConventionModel_UsesEmbeddableView(bool navigation, bool expected)
    {
        var locator = new GeneratedViewLocator
        {
            ForceSinglePageNavigation = navigation
        };
        var model = new FirstViewModel();

        var matches = locator.Match(model);

        Assert.Equal(expected, matches);
    }

    [Fact]
    public void Match_UnmappedModel_ReturnsFalse()
    {
        var locator = new GeneratedViewLocator
        {
            ForceSinglePageNavigation = true
        };
        var model = new DerivedViewModel();

        var matches = locator.Match(model);

        Assert.False(matches);
    }

    [Fact]
    public void Build_FactoryFails_PropagatesException()
    {
        var locator = new GeneratedViewLocator();
        var model = new FailingViewModel();
        var failure = new TypeLoadException("Missing view dependency");
        GeneratedViewLocator.RegisterGenerated(typeof(FailingViewModel), new(typeof(FirstView), () => throw failure), false);

        var act = () => { locator.Build(model); };

        Assert.Same(failure, Assert.Throws<TypeLoadException>(act));
    }

    [Fact]
    public void Locate_UnmappedDerivedModel_ThrowsTypeLoadException()
    {
        var locator = new GeneratedViewLocator
        {
            ForceSinglePageNavigation = true
        };
        var model = new DerivedViewModel();

        var act = () => { locator.Locate(model); };

        Assert.Contains("DerivedView in navigation mode", Assert.Throws<TypeLoadException>(act).Message);
    }

    [Fact]
    public void Locate_ConflictingRegistrations_ReportsBothViews()
    {
        var locator = new GeneratedViewLocator();
        var model = new DerivedViewModel();
        GeneratedViewLocator.RegisterGenerated(typeof(DerivedViewModel), new(typeof(FirstWindow), () => new FirstWindow()), false);
        GeneratedViewLocator.RegisterGenerated(typeof(DerivedViewModel), new(typeof(SecondWindow), () => new SecondWindow()), false);

        var act = () => { locator.Locate(model); };

        var exception = Assert.Throws<InvalidOperationException>(act);
        Assert.Contains(typeof(FirstWindow).FullName, exception.Message);
        Assert.Contains(typeof(SecondWindow).FullName, exception.Message);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Locate_LocalizedSuffix_UsesConfiguredView(bool generated, bool navigation)
    {
        IViewLocator locator = generated
            ? new GeneratedViewLocator
            {
                ForceSinglePageNavigation = navigation
            }
            : new ViewLocatorBase(typeof(GeneratedViewLocatorTests).Assembly)
            {
                ForceSinglePageNavigation = navigation
            };
        var model = new LocalizedViewModelNames.HistoriqueViewModelModeleVue();

        var view = locator.Locate(model);

        Assert.Equal(
            navigation
                ? typeof(LocalizedViewModelNames.HistoriqueViewModelVue)
                : typeof(LocalizedViewModelNames.HistoriqueViewModelFenetre),
            view.ViewType);
    }

    [Fact]
    public void RegisterWindow_ConventionPair_OverridesOnlyDesktopOnThisInstance()
    {
        var locator = new GeneratedViewLocator();
        var model = new FirstViewModel();

        locator.RegisterWindow<FirstViewModel, SecondWindow>();

        Assert.Equal(typeof(SecondWindow), locator.Locate(model).ViewType);
        Assert.Equal(typeof(FirstWindow), new GeneratedViewLocator().Locate(model).ViewType);
        locator.ForceSinglePageNavigation = true;
        Assert.Equal(typeof(FirstView), locator.Locate(model).ViewType);
    }

    private class DerivedViewModel : FirstViewModel
    {
    }

    private class FailingViewModel : FirstViewModel
    {
    }
}
