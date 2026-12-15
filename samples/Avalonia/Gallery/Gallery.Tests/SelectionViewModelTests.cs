using System.Linq;
using MvvmDialogs.Samples;
using ReactiveUI.Builder;

namespace AvaloniaGallery.Tests;

/// <summary>
/// Exercises sorting, filtering, and source changes with the gallery's offline dataset.
/// </summary>
public class SelectionViewModelTests
{
    public SelectionViewModelTests() => RxAppBuilder.CreateReactiveUIBuilder().WithCoreServices().BuildApp();

    [Fact]
    public void Countries_InitialLoad_SelectsFirstCountryInDisplayOrder()
    {
        var model = new SelectionViewModel();

        Assert.Same(model.Countries.First(), model.Countries.CurrentItem);
    }

    [Fact]
    public void SortOrders_ReverseSort_KeepsCountrySelected()
    {
        var model = new SelectionViewModel();
        var selected = model.Countries.Single(x => x.Code == "CA");
        model.Countries.CurrentItem = selected;
        var previousPosition = model.Countries.CurrentPosition;

        model.SortOrders.CurrentPosition = 1;

        Assert.Same(selected, model.Countries.CurrentItem);
        Assert.Equal(model.Countries.Count - 1 - previousPosition, model.Countries.CurrentPosition);
    }

    [Fact]
    public void SortOrders_SelectionCleared_RestoresNameOrderAndKeepsCountrySelected()
    {
        var model = new SelectionViewModel();
        var selected = model.Countries.First();
        model.SortOrders.CurrentItem = model.SortOrders[1];
        Assert.Same(selected, model.Countries.Last());

        model.SortOrders.CurrentItem = null;

        Assert.Same(selected, model.Countries.First());
        Assert.Same(selected, model.Countries.CurrentItem);
    }

    [Fact]
    public void Search_OnlyCountChanges_NotifiesSelectionStatus()
    {
        var model = new SelectionViewModel();
        var first = model.Countries.First();

        Assert.PropertyChanged(model, nameof(model.SelectionStatus), () => model.Search = first.Name);

        Assert.Same(first, model.Countries.CurrentItem);
        Assert.Equal($"{first.Label} (1 of 1)", model.SelectionStatus);
    }

    [Fact]
    public void Search_MatchingCodeAndName_IncludesBothCountries()
    {
        var model = new SelectionViewModel();

        model.Search = " me ";

        Assert.Contains(model.Countries, x => x.Code == "ME");
        Assert.Contains(model.Countries, x => x.Name == "Mexico");
    }

    [Fact]
    public void RemoveSelectedCommand_SelectionClearedAndRestored_UpdatesAvailability()
    {
        var model = new SelectionViewModel();
        model.Countries.CurrentPosition = 1;
        var remove = model.RemoveSelectedCommand;
        Assert.True(remove.CanExecute(null));

        model.Countries.CurrentPosition = -1;
        Assert.False(remove.CanExecute(null));

        model.Countries.CurrentPosition = 0;
        Assert.True(remove.CanExecute(null));
    }

    [Fact]
    public void ResetList_RemovedFilteredCountry_RestoresSelection()
    {
        var model = new SelectionViewModel
        {
            Search = "JP"
        };
        var selected = Assert.Single(model.Countries);
        model.Countries.CurrentItem = selected;
        model.RemoveSelectedCommand.Execute(null);
        Assert.Empty(model.Countries);
        Assert.False(model.RemoveSelectedCommand.CanExecute(null));

        model.ResetListCommand.Execute(null);

        Assert.Same(selected, Assert.Single(model.Countries));
        Assert.Same(selected, model.Countries.CurrentItem);
        Assert.True(model.RemoveSelectedCommand.CanExecute(null));
    }
}
