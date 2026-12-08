# CollectionView

`HanumanInstitute.MvvmDialogs.Collections` contains selectable lists for controls such as ComboBox, ListBox, and TabControl. Each collection owns its list by default.

Bind the control's `ItemsSource` to the collection and its `SelectedItem` two-way to `CurrentItem`.

```xml
<ComboBox ItemsSource="{Binding Themes}"
          SelectedItem="{Binding Themes.CurrentItem, Mode=TwoWay}" />
```

Constructors that accept `IEnumerable` copy the items. Use `.From(source)` to follow an existing observable list. Call `Dispose` to stop following.

Edit bound collections on the UI thread. This applies to both owned lists and lists followed through `.From(source)`.

### CollectionView\<T>

Holds an editable list with selection.

**.From(ObservableCollection)**: The owner and the view edit the same list.

**.From(ReadOnlyObservableCollection)**: The view stays in sync with an existing list.

ObservableCollection<T> **Source**: The data to show in the list.

**`int CurrentPosition`** is the selection index in the visible list. Check for `-1` to detect no selection. Set it to `-1` to clear selection.

**`T? CurrentItem`** gets or sets the selected item. With no selection, it returns `default(T)`, such as `null` for a reference type or `0` for `int`.

```csharp
ICollectionView<string> Languages { get; } = new CollectionView<string>(["English", "French"]);
```

### ListItemCollectionView\<T>

Pairs each value with display text in `ListItem<T>` classes.

T? **SelectedValue**: The selected value; while `CurrentItem` returns the `ListItem<T>` containing the value.

```csharp
ListItemCollectionView<Theme> Themes { get; } = new();

void InitializeThemes()
{
    Themes.Add(Theme.System, "Use system theme");
    Themes.Add(Theme.Light, "Light");
    Themes.Add(Theme.Dark, "Dark");
    Themes.SelectedValue = Theme.System;
}
```

### SortedCollectionView\<T>

Adds sorting and filtering. Use `Add`, `AddRange`, `Remove`, and `Clear` to edit the collection. `Source` is a read-only list of all items in manual order. Changes to the source, filter, or comparer update the visible list automatically.

Predicate<T>? **Filter**: Includes items that satisfy the predicate. Set it to `null` to include every item. A filtered-out item stays in the source collection.

IComparer<T>? **Comparer**: Sets display order. Set it to `null` to restore source order.

void **Move(int oldIndex, int newIndex)** reorders `Source` by index and preserves selection. The filter and comparer stay active. Items that compare equal follow the new source order.

void **Refresh()**: Reapplies the filter and comparer. Call it when an item property or external value they read changes, such as a panel's visibility or a search term.

```csharp
ISortedCollectionView<string> Countries { get; } = 
    new SortedCollectionView<string>(["Canada", "Japan", "France"]);

void SearchCountries(string search)
{
    Countries.Filter = country => country.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
    Countries.Comparer = StringComparer.OrdinalIgnoreCase;
}
```

### WorkspaceCollectionView

Use for ViewModels that handle [lifecycle events](viewmodels.md), such as document tabs, tool panels, or quickbar slots. The workspace supports selection, filtering, sorting, and moves.

Disposing the workspace closes its tracked ViewModels and releases its subscriptions. For a workspace created with `.From(source)`, the external list keeps its items.

void **Add(item)**: Adds the ViewModel and calls `IViewLoaded.OnLoaded()` once, even if the item is filtered out. Adding the same instance again has no effect. Adding to an empty visible list selects the first visible item. Set `CurrentItem` to select a newly added visible item explicitly.

void **AddRange(items)**: Applies `Add` to each ViewModel in order.

bool **RequestCloseAsync(item)**: Asks the item to close and returns whether the request removed it. Bind a tab's close command to this operation or raise `ICloseable.RequestClose` from its ViewModel.

bool **RequestCloseAllAsync()**: Closes all items, including filtered-out items. It stops on a veto and returns `true` when the workspace is empty.

```csharp
public void OnClosing(CancelEventArgs e) =>
    e.Cancel = Documents.Source.Count > 0;

public async Task OnClosingAsync(CancelEventArgs e) =>
    e.Cancel = !await Documents.RequestCloseAllAsync();
```