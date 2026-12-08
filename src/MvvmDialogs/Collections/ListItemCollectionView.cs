using System.Collections.ObjectModel;
using System.Globalization;

namespace HanumanInstitute.MvvmDialogs.Collections;

/// <summary>
/// An observable list of labeled values with typed selection.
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

    // Follows the source and observes its initially selected choice.
    private ListItemCollectionView(ObservableCollection<ListItem<T>> source)
        : base(source, follow: true)
    {
        ObserveSelection();
    }

    // Follows a read-only list and observes its initially selected choice.
    private ListItemCollectionView(ReadOnlyObservableCollection<ListItem<T>> source)
        : base(source, source)
    {
        ObserveSelection();
    }

    /// <summary>
    /// Follows an editable list of labeled values and applies edits to it.
    /// Call Dispose() when you finish using the view to unsubscribe from the source.
    /// </summary>
    /// <param name="source">The collection to follow on the view's thread.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
    public new static ListItemCollectionView<T> From(ObservableCollection<ListItem<T>> source) => new(source.CheckNotNull());

    /// <summary>
    /// Follows a read-only list of labeled values. Edit the source through its owner.
    /// Call Dispose() when you finish using the view to unsubscribe from the source.
    /// </summary>
    /// <param name="source">The collection to follow on the view's thread.</param>
    /// <exception cref="ArgumentNullException">The source is null.</exception>
    public new static ListItemCollectionView<T> From(ReadOnlyObservableCollection<ListItem<T>> source) => new(source.CheckNotNull());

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
        base.Add(item);
        return item;
    }

    /// <summary>
    /// Gets the selected value or selects the first matching choice.
    /// </summary>
    public T? SelectedValue
    {
        get => CurrentItem is { } item ? item.Value : default;
        set => CurrentItem = Source.FirstOrDefault(x => EqualityComparer<T>.Default.Equals(x.Value, value!));
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        base.Dispose();
        ObserveSelection();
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
        var item = CurrentItem;
        if (ReferenceEquals(_observed, item))
        {
            return;
        }
        if (_observed != null)
        {
            _observed.PropertyChanged -= _itemChanged;
        }
        _observed = item;
        if (item == null)
        {
            _itemChanged = null;
            return;
        }
        var weakView = new WeakReference<ListItemCollectionView<T>>(this);
        _itemChanged = OnItemChanged;
        item.PropertyChanged += _itemChanged;

        // Uses the original item to detach after the view is collected.
        void OnItemChanged(object? sender, PropertyChangedEventArgs args)
        {
            if (!weakView.TryGetTarget(out var view))
            {
                item.PropertyChanged -= OnItemChanged;
                return;
            }
            if (string.IsNullOrEmpty(args.PropertyName) || args.PropertyName == nameof(ListItem<T>.Value))
            {
                view.OnPropertyChanged(nameof(SelectedValue));
            }
        }
    }
}
