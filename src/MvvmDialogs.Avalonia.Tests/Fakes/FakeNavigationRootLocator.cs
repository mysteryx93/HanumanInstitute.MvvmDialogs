namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

// Maps the navigation model to a layout or a window through the reflection locator's extension points.
public class FakeNavigationRootLocator<TRoot> : ViewLocatorBase
    where TRoot : Control, new()
{
    private static readonly bool s_window = typeof(Window).IsAssignableFrom(typeof(TRoot));

    public FakeNavigationRootLocator() => ForceSinglePageNavigation = true;

    public override ViewDefinition Locate(object viewModel) =>
        viewModel is NavigationManager && !s_window ? new(typeof(TRoot), static () => new TRoot()) : base.Locate(viewModel);

    public override ViewDefinition? LocateNavigationWindow(INavigationHistory navigation) =>
        s_window ? new(typeof(TRoot), static () => new TRoot()) : null;
}
