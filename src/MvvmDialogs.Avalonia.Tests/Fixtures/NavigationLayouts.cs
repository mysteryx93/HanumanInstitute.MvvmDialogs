namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

public static class NavigationLayouts
{
    public class CustomLayout : UserControl
    {
        public CustomLayout()
        {
            NavigationPresenter = new NavigationPresenter();
            Content = new Grid { Children = { NavigationPresenter } };
        }

        public NavigationPresenter NavigationPresenter { get; }
    }

    // Maps every navigation to the supplied layout or window instance.
    public static ViewLocatorBase LayoutLocator(Control layout) => new LayoutViewLocator(layout) { ForceSinglePageNavigation = true };

    // A window whose content presents the pages, like the manager's default navigation window.
    public static Window NewNavigationWindow() => new() { Content = new NavigationPresenter() };

    // Maps the navigation model to a layout or a window by overriding the reflection locator's extension points.
    private class LayoutViewLocator(Control layout) : ViewLocatorBase
    {
        public override ViewDefinition Locate(object viewModel) =>
            viewModel is NavigationManager && layout is not Window ? new(layout.GetType(), () => layout) : base.Locate(viewModel);

        public override ViewDefinition? LocateNavigationWindow(INavigationHistory navigation) =>
            layout is Window ? new(layout.GetType(), () => layout) : null;
    }
}