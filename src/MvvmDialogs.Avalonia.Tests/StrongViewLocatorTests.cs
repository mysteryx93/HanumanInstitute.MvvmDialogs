using Avalonia.Controls.ApplicationLifetimes;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

/// <summary>
/// Verifies explicit mappings for dialogs and Avalonia templates.
/// </summary>
public class StrongViewLocatorTests
{
    [Fact]
    public void Match_RegisteredViews_SelectsOnlyEmbeddableControls()
    {
        var locator = new StrongViewLocator();
        locator.Register<FirstViewModel, FirstView>();
        locator.RegisterWindow<SecondViewModel, SecondWindow>();

        Assert.True(locator.Match(new FirstViewModel()));
        Assert.False(locator.Match(new SecondViewModel()));
        Assert.False(locator.Match(new ThirdViewModel()));
    }

    /// <summary>
    /// Looks up a pair registered before Avalonia selected the application's lifetime.
    /// </summary>
    [Fact]
    public async Task Locate_LifetimeAssignedAfterRegistration_SelectsNavigationView()
    {
        var locator = new StrongViewLocator();
        locator.Register<FirstViewModel, FirstView, FirstWindow>();
        var model = new FirstViewModel();
        await using var session = new HeadlessSession(typeof(SingleViewApplication));

        await session.Run(() =>
        {
            var view = locator.Locate(model);

            Assert.Equal(typeof(FirstView), view.ViewType);
        });
    }

    /// <summary>
    /// Lets Avalonia embed the navigation view from a paired registration.
    /// </summary>
    [Fact]
    public void Match_PairInNavigationMode_MatchesNavigationControl()
    {
        var locator = new StrongViewLocator
        {
            ForceSinglePageNavigation = true
        };
        locator.Register<FirstViewModel, FirstView, FirstWindow>();
        var model = new FirstViewModel();

        var matches = locator.Match(model);

        Assert.True(matches);
    }

    /// <summary>
    /// Uses the same custom factory in either display mode.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Create_CustomRegistration_UsesFactoryInEitherMode(bool navigation)
    {
        var locator = new StrongViewLocator
        {
            ForceSinglePageNavigation = navigation
        };
        var model = new FirstViewModel();
        var view = Mock.Of<IView>();
        locator.RegisterCustom<FirstViewModel, IView>(() => view);

        var created = locator.Create(model);

        Assert.Same(view, created);
    }

    private class SingleViewApplication : Application
    {
        // Starts a headless application with a single-view lifetime.
        public static AppBuilder BuildAvaloniaApp() =>
            AppBuilder.Configure<SingleViewApplication>().UseHeadless(new());

                public override void RegisterServices()
        {
            ApplicationLifetime = Mock.Of<ISingleViewApplicationLifetime>();
            base.RegisterServices();
        }
    }
}
