using System.Linq;
using MvvmDialogs.Samples;

namespace AvaloniaGallery.Tests;

/// <summary>
/// Exercises sorting, filtering, and source changes with the gallery's offline dataset.
/// </summary>
public class SelectionViewModelTests
{
    /// <summary>
    /// Keeps the same country selected as the sort reverses its position.
    /// </summary>
    [Fact]
    public void SortOrders_ReverseSort_KeepsCountrySelected()
    {
        var model = new SelectionViewModel();
        var selected = model.Countries.Single(country => country.Code == "CA");
        model.Countries.CurrentItem = selected;
        var previousPosition = model.Countries.CurrentPosition;

        model.SortOrders.CurrentPosition = 1;

        Assert.Same(selected, model.Countries.CurrentItem);
        Assert.Equal(model.Countries.Count - 1 - previousPosition, model.Countries.CurrentPosition);
    }

    /// <summary>
    /// Includes exact code matches alongside partial country name matches.
    /// </summary>
    [Fact]
    public void Search_MatchingCodeAndName_IncludesBothCountries()
    {
        var model = new SelectionViewModel();

        model.Search = " me ";

        Assert.Contains(model.Countries, country => country.Code == "ME");
        Assert.Contains(model.Countries, country => country.Name == "Mexico");
    }

    /// <summary>
    /// Restores the matching country without clearing the search.
    /// </summary>
    [Fact]
    public void ResetList_RemovedFilteredCountry_RestoresSelection()
    {
        var model = new SelectionViewModel
        {
            Search = "JP"
        };
        var selected = model.Countries.CurrentItem;
        model.RemoveSelectedCommand.Execute(null);
        Assert.Empty(model.Countries);
        Assert.False(model.RemoveSelectedCommand.CanExecute(null));

        model.ResetListCommand.Execute(null);

        Assert.Same(selected, Assert.Single(model.Countries));
        Assert.Same(selected, model.Countries.CurrentItem);
        Assert.True(model.RemoveSelectedCommand.CanExecute(null));
    }
}
