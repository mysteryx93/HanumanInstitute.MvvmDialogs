using System.Globalization;

namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// An editable list of labeled values with typed selection.
/// </summary>
/// <typeparam name="T">The type of value each choice represents.</typeparam>
public class ListItemCollectionView<T> : CollectionView<ListItem<T>>
{
    private ListItem<T>? _observed;
    private PropertyChangedEventHandler? _itemChanged;

    /// <summary>
    /// Creates an empty list.
    /// </summary>
    public ListItemCollectionView() { }

    /// <summary>
    /// Creates a list initialized with the supplied choices.
    /// </summary>
    /// <param name="items">The initial choices to copy into the list.</param>
    public ListItemCollectionView(IEnumerable<ListItem<T>> items)
        : base(items)
    {
        ObserveSelection();
    }

    /// <summary>
    /// Adds a value with its invariant string representation.
    /// </summary>
    /// <param name="value">The value to add.</param>
    /// <returns>The choice added to the list.</returns>
    public ListItem<T> Add(T value) => Add(value, Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty);

    /// <summary>
    /// Adds a value with its display text.
    /// </summary>
    /// <param name="value">The value to add.</param>
    /// <param name="text">The text displayed for the value.</param>
    /// <returns>The choice added to the list.</returns>
    public ListItem<T> Add(T value, string text)
    {
        var item = new ListItem<T>(value, text);
        Source.Add(item);
        return item;
    }

    /// <summary>
    /// Gets the selected value or selects the first matching choice.
    /// </summary>
    public T? SelectedValue
    {
        get => CurrentItem is { } item ? item.Value : default;
        set => CurrentItem = Source.FirstOrDefault(item => EqualityComparer<T>.Default.Equals(item.Value, value!));
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string name)
    {
        base.OnPropertyChanged(name);
        if (name == nameof(CurrentItem))
        {
            ObserveSelection();
            base.OnPropertyChanged(nameof(SelectedValue));
        }
    }

    // Observe the selected value without allowing the item to retain the view.
    private void ObserveSelection()
    {
        if (ReferenceEquals(_observed, CurrentItem)) { return; }
        if (_observed != null) { _observed.PropertyChanged -= _itemChanged; }
        _observed = CurrentItem;
        if (_observed == null) { _itemChanged = null; return; }
        var weak = new WeakReference<ListItemCollectionView<T>>(this);
        PropertyChangedEventHandler? handler = null;
        handler = (sender, args) =>
        {
            if (!weak.TryGetTarget(out var view))
            {
                ((ListItem<T>)sender!).PropertyChanged -= handler;
            }
            else if (string.IsNullOrEmpty(args.PropertyName) || args.PropertyName == nameof(ListItem<T>.Value))
            {
                view.OnPropertyChanged(nameof(SelectedValue));
            }
        };
        _itemChanged = handler;
        _observed.PropertyChanged += handler;
    }
}
