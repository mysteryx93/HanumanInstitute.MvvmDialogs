namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

public class DesktopNavigationLayout : UserControl
{
    public DesktopNavigationLayout()
    {
        NavigationPresenter = new NavigationPresenter();
        Content = new DockPanel { Children = { new Button { Content = "Back" }, NavigationPresenter } };
    }

    public NavigationPresenter NavigationPresenter { get; }
}
