using System.Collections.ObjectModel;
using System.Linq;
using MvvmDialogs.Samples;

namespace AvaloniaGallery.Controls;

/// <summary>
/// Goes back one page, or through its menu to any earlier page.
/// </summary>
public class BackToButton : SplitButton
{
    /// <summary>
    /// Identifies the history to navigate.
    /// </summary>
    public static readonly StyledProperty<INavigationHistory?> NavigationHistoryProperty =
        AvaloniaProperty.Register<BackToButton, INavigationHistory?>(nameof(NavigationHistory));

    private readonly ObservableCollection<MenuItem> _pages = new();

    /// <summary>
    /// Builds the button and its menu.
    /// </summary>
    public BackToButton()
    {
        Content = "Back";
        var menu = new MenuFlyout
        {
            Placement = PlacementMode.BottomEdgeAlignedRight,
            ItemsSource = _pages
        };
        menu.Opening += (_, _) => ListPreviousPages();
        menu.Closed += (_, _) => _pages.Clear();
        Flyout = menu;
        Click += async (_, _) =>
        {
            if (NavigationHistory is { } navigation)
            {
                await navigation.GoBackAsync();
            }
        };
    }

    /// <summary>
    /// Gets or sets the history to navigate.
    /// </summary>
    public INavigationHistory? NavigationHistory
    {
        get => GetValue(NavigationHistoryProperty);
        set => SetValue(NavigationHistoryProperty, value);
    }

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(SplitButton);

    // Lists the pages below the current one, newest first.
    private void ListPreviousPages()
    {
        if (NavigationHistory is not { } navigation)
        {
            return;
        }
        foreach (var page in navigation.History.Reverse().Skip(1))
        {
            var item = new MenuItem
            {
                Header = IAppPage.TitleOf(page)
            };
            item.Click += async (_, _) => await navigation.GoBackAsync(page);
            _pages.Add(item);
        }
    }
}
