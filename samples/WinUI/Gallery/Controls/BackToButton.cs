using System.Linq;
using Microsoft.UI.Xaml.Controls;

namespace MvvmDialogs.Samples.Controls;

/// <summary>
/// Goes back one page, or through its menu to any earlier page.
/// </summary>
public partial class BackToButton : ContentControl
{
    /// <summary>
    /// Identifies the history to navigate.
    /// </summary>
    public static readonly DependencyProperty NavigationHistoryProperty = DependencyProperty.Register(
        nameof(NavigationHistory),
        typeof(INavigationHistory),
        typeof(BackToButton),
        new PropertyMetadata(null));

    private readonly MenuFlyout _menu = new()
    {
        Placement = Microsoft.UI.Xaml.Controls.Primitives.FlyoutPlacementMode.BottomEdgeAlignedLeft
    };

    /// <summary>
    /// Builds the split button and its menu.
    /// </summary>
    public BackToButton()
    {
        _menu.Opening += (_, _) => ListPreviousPages();
        _menu.Closed += (_, _) => _menu.Items.Clear();
        var button = new SplitButton
        {
            Content = "Back",
            Flyout = _menu
        };
        button.Click += async (_, _) =>
        {
            if (NavigationHistory is { } navigation)
            {
                await navigation.GoBackAsync();
            }
        };
        Content = button;
    }

    /// <summary>
    /// Gets or sets the history to navigate.
    /// </summary>
    public INavigationHistory? NavigationHistory
    {
        get => (INavigationHistory?)GetValue(NavigationHistoryProperty);
        set => SetValue(NavigationHistoryProperty, value);
    }

    // Lists the pages below the current one, newest first.
    private void ListPreviousPages()
    {
        if (NavigationHistory is not { } navigation)
        {
            return;
        }
        foreach (var page in navigation.History.Reverse().Skip(1))
        {
            var item = new MenuFlyoutItem
            {
                Text = IAppPage.TitleOf(page)
            };
            item.Click += async (_, _) => await navigation.GoBackAsync(page);
            _menu.Items.Add(item);
        }
    }
}
