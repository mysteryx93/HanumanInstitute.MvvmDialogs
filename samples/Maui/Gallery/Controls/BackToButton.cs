using System.Linq;
using MvvmDialogs.Samples;

namespace MauiGallery.Controls;

/// <summary>
/// Lists earlier pages in an action sheet and goes back to the chosen one.
/// </summary>
public partial class BackToButton : Button
{
    /// <summary>
    /// Identifies the history to navigate.
    /// </summary>
    public static readonly BindableProperty NavigationHistoryProperty = BindableProperty.Create(
        nameof(NavigationHistory),
        typeof(INavigationHistory),
        typeof(BackToButton));

    /// <summary>
    /// Opens the action sheet when clicked.
    /// </summary>
    public BackToButton()
    {
        Text = "Back to…";
        Clicked += async (_, _) => await ChoosePageAsync();
    }

    /// <summary>
    /// Gets or sets the history to navigate.
    /// </summary>
    public INavigationHistory? NavigationHistory
    {
        get => (INavigationHistory?)GetValue(NavigationHistoryProperty);
        set => SetValue(NavigationHistoryProperty, value);
    }

    // Offers the pages below the current one, newest first.
    private async Task ChoosePageAsync()
    {
        if (NavigationHistory is not { } navigation || Window?.Page is not { } owner)
        {
            return;
        }
        var pages = navigation.History.Reverse().Skip(1).ToArray();
        var titles = pages.Select(IAppPage.TitleOf).ToArray();
        var choice = await owner.DisplayActionSheetAsync("Back to", "Cancel", null, titles);
        var index = Array.IndexOf(titles, choice);
        if (index >= 0)
        {
            await navigation.GoBackAsync(pages[index]);
        }
    }
}
