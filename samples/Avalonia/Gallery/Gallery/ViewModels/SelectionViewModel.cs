using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using HanumanInstitute.MvvmDialogs.Collections;

namespace MvvmDialogs.Samples;

/// <summary>
/// Filters and sorts the country list while showing the current selection.
/// </summary>
public class SelectionViewModel : INotifyPropertyChanged
{
    private const string NameAscending = "Name A–Z";
    private const string NameDescending = "Name Z–A";
    private const string IsoCode = "ISO code";

    private readonly SortedCollectionView<CountryViewModel> _countries = new(CountryData.All);
    private string _search = string.Empty;

    public SelectionViewModel()
    {
        ApplySort();
        SortOrders.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(SortOrders.CurrentItem))
            {
                ApplySort();
            }
        };

        var remove = new Command(RemoveSelected, () => Countries.CurrentPosition >= 0);
        RemoveSelectedCommand = remove;
        ResetListCommand = new Command(RestoreCountries);
        Countries.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName is nameof(Countries.CurrentItem) or nameof(Countries.CurrentPosition) or nameof(Countries.Count))
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(SelectionStatus)));
                remove.RaiseCanExecuteChanged();
            }
        };
    }
    public event PropertyChangedEventHandler? PropertyChanged;

    public ISortedCollectionView<CountryViewModel> Countries => _countries;

    public ICollectionView<string> SortOrders { get; } = new CollectionView<string>(
        new[]
        {
            NameAscending, NameDescending, IsoCode
        });

    public string Search
    {
        get => _search;
        set
        {
            var search = value ?? string.Empty;
            if (_search == search)
            {
                return;
            }
            _search = search;
            ApplyFilter(search.Trim());
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Search)));
        }
    }

    public string SelectionStatus => Countries.CurrentItem is { } country ? $"{country.Label} ({Countries.CurrentPosition + 1} of {Countries.Count})" :
        Countries.Count == 0 ? "No matching countries" : "No country selected";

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

    // Restore missing rows in one notification and retain existing country instances.
    private void RestoreCountries()
    {
        var present = new HashSet<CountryViewModel>(_countries.Source);
        _countries.AddRange(CountryData.All.Where(x => !present.Contains(x)));
    }

    private sealed class Command(Action execute, Func<bool>? canExecute = null) : ICommand
    {
                public event EventHandler? CanExecuteChanged;

                public bool CanExecute(object? parameter) => canExecute?.Invoke() ?? true;

                public void Execute(object? parameter) => execute();

        // Asks the control to recheck whether the command is available.
        internal void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
