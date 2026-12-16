namespace HanumanInstitute.MvvmDialogs.WinUI.Tests;

public class NavigationRegistrationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RegisterNavigation_LayoutAndWindow_UsesDefaultManagerMappings(bool useFactories)
    {
        var locator = new StrongViewLocator();
        if (useFactories)
        {
            locator.RegisterNavigationLayout<Grid>(() => throw new InvalidOperationException());
            locator.RegisterNavigationWindow<Window>(() => throw new InvalidOperationException());
        }
        else
        {
            locator.RegisterNavigationLayout<Grid>();
            locator.RegisterNavigationWindow<Window>();
        }

        Action registerAnotherLayout = () => locator.Register<NavigationManager, Grid>();
        Action registerAnotherWindow = () => locator.RegisterWindow<NavigationManager, Window>();

        Assert.Throws<ArgumentException>(registerAnotherLayout);
        Assert.Throws<ArgumentException>(registerAnotherWindow);
    }
}
