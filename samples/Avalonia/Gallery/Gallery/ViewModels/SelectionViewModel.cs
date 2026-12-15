using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using HanumanInstitute.MvvmDialogs.Collections;
using ReactiveUI.Binding;
using ReactiveUI.Primitives;

namespace MvvmDialogs.Samples;

/// <summary>
/// Filters and sorts the country list while showing the current selection.
/// </summary>
public partial class SelectionViewModel : ReactiveObject
{
    private const string NameAscending = "Name A–Z";
    private const string NameDescending = "Name Z–A";
    private const string IsoCode = "ISO code";

    private readonly SortedCollectionView<CountryViewModel> _countries = new();

    public SelectionViewModel()
    {
        SortOrders.WhenAnyValue(x => x.CurrentPosition).Subscribe(_ => ApplySort());
        _countries.AddRange(CountryData.All);

        this.WhenAnyValue(x => x.Search).Subscribe(search => ApplyFilter(search.Trim()));
        Countries.WhenAnyValue(x => x.CurrentItem, x => x.CurrentPosition, x => x.Count)
            .Subscribe(_ => this.RaisePropertyChanged(nameof(SelectionStatus)));

        var hasSelection = Countries.WhenAnyValue(x => x.CurrentPosition, (position) => position >= 0);
        RemoveSelectedCommand = ReactiveCommand.Create(RemoveSelected, hasSelection);
        ResetListCommand = ReactiveCommand.Create(RestoreCountries);
    }

    public ISortedCollectionView<CountryViewModel> Countries => _countries;

    public ICollectionView<string> SortOrders { get; } =
        new CollectionView<string>(new[] { NameAscending, NameDescending, IsoCode });

    public string Search
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value ?? string.Empty);
    } = string.Empty;

    public string SelectionStatus => Countries.CurrentItem is { } country ? $"{country.Label} ({Countries.CurrentPosition + 1} of {Countries.Count})" :
        Countries.Count == 0 ? "No matching countries" : "No country selected";

    /// <summary>
    /// Removes the selected country when a selection is available.
    /// </summary>
    public ICommand RemoveSelectedCommand { get; }

    /// <summary>
    /// Restores every country while keeping the current search and sort order.
    /// </summary>
    public ICommand ResetListCommand { get; }

    // Includes exact code matches and partial name matches in the same results.
    private void ApplyFilter(string search) =>
        Countries.Filter = search.Length == 0
            ? null
            : country => country.Code.Equals(search, StringComparison.OrdinalIgnoreCase) ||
                         country.Name.Contains(search, StringComparison.OrdinalIgnoreCase);

    // Selection stays with the same country as its visible position changes.
    private void ApplySort() => Countries.Comparer = SortOrders.CurrentItem switch
    {
        NameDescending => Comparer<CountryViewModel>.Create(static (x, y) =>
            StringComparer.OrdinalIgnoreCase.Compare(y.Name, x.Name)),
        IsoCode => Comparer<CountryViewModel>.Create(static (x, y) => StringComparer.Ordinal.Compare(x.Code, y.Code)),
        _ => Comparer<CountryViewModel>.Create(static (x, y) =>
            StringComparer.OrdinalIgnoreCase.Compare(x.Name, y.Name))
    };

    // Removing the selected country also reconciles selection.
    private void RemoveSelected()
    {
        if (Countries.CurrentItem is { } country)
        {
            _countries.Remove(country);
        }
    }

    // Restore missing countries while keeping the current search and sort order.
    private void RestoreCountries()
    {
        var present = new HashSet<CountryViewModel>(_countries.Source);
        _countries.AddRange(CountryData.All.Where(x => !present.Contains(x)));
    }
}
