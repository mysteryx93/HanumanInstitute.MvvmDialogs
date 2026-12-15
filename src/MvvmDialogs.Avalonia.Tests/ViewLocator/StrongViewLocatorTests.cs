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

    [Trait("Category", "Integration")]
    [Fact(Explicit = true)]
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

    [Trait("Category", "Integration")]
    [Fact(Explicit = true)]
    public async Task Build_ViewFailsToBuild_Throws()
    {
        var locator = new StrongViewLocator();
        locator.Register<FirstViewModel, BrokenView>();
        await using var session = new HeadlessSession(typeof(SingleViewApplication));

        await session.Run(() =>
        {
            var act = () => locator.Build(new FirstViewModel());

            Assert.Equal("The view failed.", Assert.Throws<System.Reflection.TargetInvocationException>(act).InnerException!.Message);
        });
    }

    [Trait("Category", "Integration")]
    [Fact(Explicit = true)]
    public async Task Build_UnregisteredModel_ShowsPlaceholder()
    {
        var locator = new StrongViewLocator();
        await using var session = new HeadlessSession(typeof(SingleViewApplication));

        await session.Run(() =>
        {
            var view = locator.Build(new FirstViewModel());

            Assert.Contains(typeof(FirstViewModel).FullName!, Assert.IsType<TextBlock>(view).Text);
        });
    }

    private class BrokenView : UserControl
    {
        public BrokenView() => throw new InvalidOperationException("The view failed.");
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
