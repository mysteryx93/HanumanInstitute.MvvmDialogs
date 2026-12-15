using Microsoft.UI.Xaml.Controls;

namespace MvvmDialogs.Samples.Views;

/// <summary>
/// Shows a Back button above the pages and the navigation history below them.
/// </summary>
public partial class NavigationManagerView : UserControl
{
    public NavigationManagerView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Bindings.Update();
    }

    private INavigationHistory? Navigation => DataContext as INavigationHistory;
}
