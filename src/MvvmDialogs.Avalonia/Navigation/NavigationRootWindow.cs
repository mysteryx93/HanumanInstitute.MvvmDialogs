namespace HanumanInstitute.MvvmDialogs.Avalonia.Navigation;

/// <summary>
/// The default application main window for single-view applications on desktop. 
/// </summary>
public class NavigationRootWindow : Window
{
    static NavigationRootWindow()
    {
        TitleProperty.OverrideDefaultValue<NavigationRootWindow>(nameof(NavigationRootWindow));
        WidthProperty.OverrideDefaultValue<NavigationRootWindow>(600);
        HeightProperty.OverrideDefaultValue<NavigationRootWindow>(450);
    }

    /// <summary>
    /// Initializes a new instance of the NavigationRootWindow control.
    /// </summary>
    public NavigationRootWindow()
    {
        Classes.Add("navigation-root");
        Content = new NavigationPresenter();
    }
}
