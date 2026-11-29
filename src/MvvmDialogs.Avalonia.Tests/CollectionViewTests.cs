using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia.Data;
using HanumanInstitute.MvvmDialogs.Collections;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

/// <summary>
/// Exercises the platform-neutral collection contracts through their public binding APIs.
/// </summary>
public class CollectionViewTests
{
    /// <summary>
    /// Keeps selection on the same instance when an equal item also appears in the list.
    /// </summary>
    [Fact]
    public void Move_EqualModels_PreservesSelectedInstance()
    {
        var first = new Row("same");
        var second = new Row("same");
        var view = new CollectionView<Row>([first, second])
        {
            CurrentItem = second
        };
        NotifyCollectionChangedEventArgs changed = null;
        view.CollectionChanged += (_, args) => changed = args;

        view.Move(1, 0);

        Assert.Equal(NotifyCollectionChangedAction.Move, changed.Action);
        Assert.Same(second, view.CurrentItem);
        Assert.Equal(0, view.CurrentPosition);
    }

    /// <summary>
    /// Chooses a neighbor after removal and clears selection when the list empties.
    /// </summary>
    [Fact]
    public void Remove_CurrentItem_SelectsNextThenPrevious()
    {
        var view = new CollectionView<string>(["one", "two", "three"])
        {
            CurrentPosition = 1
        };
        var selected = new List<string>();
        view.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(view.CurrentItem))
            {
                selected.Add(view.CurrentItem);
            }
        };

        view.Remove("two");
        view.Remove("three");
        view.Clear();

        Assert.Equal(
            new[]
            {
                "three", "one", null
            },
            selected);
        Assert.Equal(-1, view.CurrentPosition);
    }

    /// <summary>
    /// Distinguishes selecting a default value from clearing selection.
    /// </summary>
    [Fact]
    public void CurrentPosition_ValueTypeDefault_DistinguishesNoSelection()
    {
        ICollectionView<int> view = new CollectionView<int>([0, 1]);
        var position = view.CurrentPosition;

        view.CurrentPosition = -1;

        Assert.Equal(0, position);
        Assert.Equal(-1, view.CurrentPosition);
        Assert.Equal(0, view.CurrentItem);
    }

    /// <summary>
    /// Allows a null value to represent a selectable choice.
    /// </summary>
    [Fact]
    public void SelectedValue_NullChoice_SelectsItemAndNotifiesBinding()
    {
        var choices = new ListItemCollectionView<string>();
        choices.Add("custom", "Custom");
        var automatic = choices.Add(null, "Automatic");
        var notifications = new List<string>();
        choices.PropertyChanged += (_, e) => notifications.Add(e.PropertyName);

        choices.SelectedValue = null;

        Assert.Same(automatic, choices.CurrentItem);
        Assert.Contains(nameof(choices.SelectedValue), notifications);
    }

    /// <summary>
    /// Keeps an explicitly cleared selection when an item is inserted.
    /// </summary>
    [Fact]
    public void CurrentItem_SourceMutates_PreservesExplicitlyClearedSelection()
    {
        var view = new CollectionView<int>([1, 2])
        {
            CurrentPosition = -1
        };

        view.Source.Insert(0, 3);

        Assert.Equal(-1, view.CurrentPosition);
    }

    /// <summary>
    /// Adds the item in source order and shows it at its sorted position.
    /// </summary>
    [Fact]
    public void Add_SortedAndFilteredItems_UpdatesOwnedSourceAndDisplay()
    {
        var view = new SortedCollectionView<int>([6, 2, 1])
        {
            Filter = item => item % 2 == 0,
            Comparer = Comparer<int>.Default
        };

        view.Add(4);

        Assert.Equal([2, 4, 6], view.ToArray());
        Assert.Equal([6, 2, 1, 4], view.Source);
        Assert.Equal(6, view.CurrentItem);
    }

    /// <summary>
    /// Keeps equal sort keys in source order and preserves selection by identity.
    /// </summary>
    [Fact]
    public void Comparer_EqualSortKeys_PreservesSourceOrderAndSelectedInstance()
    {
        var a = new Row("b");
        var b = new Row("a");
        var c = new Row("b");
        var source = new ObservableCollection<Row>([a, b, c]);
        var view = new SortedCollectionView<Row>(source)
        {
            CurrentItem = c
        };

        view.Comparer = Comparer<Row>.Create((x, y) => string.CompareOrdinal(x.Name, y.Name));

        Assert.Same(a, view[1]);
        Assert.Same(c, view[2]);
        Assert.Same(c, view.CurrentItem);
        Assert.Equal(2, view.CurrentPosition);
    }

    /// <summary>
    /// Moves in source order while keeping the visible selection under a filter.
    /// </summary>
    [Fact]
    public void Move_FilteredView_UsesSourceIndices()
    {
        ISortedCollectionView<int> view = new SortedCollectionView<int>([2, 1, 4, 3])
        {
            Filter = item => item % 2 == 0
        };

        view.Move(0, 3);

        Assert.Equal([1, 4, 3, 2], view.Source);
        Assert.Equal([4, 2], view);
        Assert.Equal(2, view.CurrentItem);
        Assert.Equal(1, view.CurrentPosition);
    }

    /// <summary>
    /// Keeps distinct keys sorted and reorders equal keys according to the source.
    /// </summary>
    [Fact]
    public void Move_SortedView_ReordersEqualKeys()
    {
        var first = new Row("b");
        var lower = new Row("a");
        var last = new Row("b");
        var view = new SortedCollectionView<Row>([first, lower, last])
        {
            Comparer = Comparer<Row>.Create((x, y) => string.CompareOrdinal(x.Name, y.Name)),
            CurrentItem = last
        };

        view.Move(2, 0);

        Assert.Same(last, view.Source[0]);
        Assert.Same(lower, view[0]);
        Assert.Same(last, view[1]);
        Assert.Same(first, view[2]);
        Assert.Same(last, view.CurrentItem);
        Assert.Equal(1, view.CurrentPosition);
    }

    /// <summary>
    /// Reevaluates a filter after a value captured by the predicate changes.
    /// </summary>
    [Fact]
    public void Refresh_ChangedPredicateState_ReevaluatesOwnedItems()
    {
        var minimum = 2;
        var view = new SortedCollectionView<int>([1, 2, 3])
        {
            Filter = value => value >= minimum
        };
        minimum = 3;

        view.Refresh();

        Assert.Equal([3], view.ToArray());
        Assert.Equal(3, view.CurrentItem);
    }

    /// <summary>
    /// Keeps the existing filter and visible items if the replacement fails.
    /// </summary>
    [Fact]
    public void Filter_ThrowingPredicate_PreservesPreviousProjection()
    {
        var view = new SortedCollectionView<int>([1, 2, 3])
        {
            Filter = x => x > 1
        };
        var previous = view.Filter;

        var act = () => { view.Filter = _ => throw new InvalidOperationException(); };

        Assert.Throws<InvalidOperationException>(act);
        Assert.Same(previous, view.Filter);
        Assert.Equal([2, 3], view.ToArray());
    }

    /// <summary>
    /// Keeps the owned copy after the original observable collection is edited.
    /// </summary>
    [Fact]
    public void Refresh_OriginalObservableCollectionChanged_RetainsOwnedItems()
    {
        var source = new ObservableCollection<int>([10, 20]);
        var view = new SortedCollectionView<int>(source)
        {
            CurrentPosition = 1
        };
        source.RemoveAt(0);

        view.Refresh();

        Assert.Equal([10, 20], view.ToArray());
        Assert.Equal(1, view.CurrentPosition);
        Assert.Equal(20, view.CurrentItem);
    }

    /// <summary>
    /// Removes a hidden item without publishing a change to the visible list.
    /// </summary>
    [Fact]
    public void Remove_FilteredOutItem_RemovesItFromTheOwnedList()
    {
        var view = new SortedCollectionView<int>([1, 2])
        {
            Filter = item => item > 1
        };
        var changes = new List<NotifyCollectionChangedAction>();
        view.CollectionChanged += (_, args) => changes.Add(args.Action);

        var removed = view.Remove(1);

        Assert.True(removed);
        Assert.Equal([2], view.Source);
        Assert.Equal([2], view.ToArray());
        Assert.Empty(changes);
    }

    /// <summary>
    /// Appends a snapshot when the collection supplies its own additions.
    /// </summary>
    [Fact]
    public void AddRange_OwnSource_AppendsSnapshotWithOneNotification()
    {
        var view = new CollectionView<int>([1, 2])
        {
            CurrentPosition = 1
        };
        var changes = new List<NotifyCollectionChangedAction>();
        view.CollectionChanged += (_, args) => changes.Add(args.Action);

        ((ICollectionView<int>)view).AddRange(view.Source);

        Assert.Equal([1, 2, 1, 2], view.ToArray());
        Assert.Equal([NotifyCollectionChangedAction.Reset], changes);
        Assert.Equal(1, view.CurrentPosition);
    }

    /// <summary>
    /// Appends the batch in source order and publishes the sorted view once.
    /// </summary>
    [Fact]
    public void AddRange_SortedView_UpdatesDisplayOnce()
    {
        ISortedCollectionView<int> view = new SortedCollectionView<int>([4])
        {
            Comparer = Comparer<int>.Default
        };
        var changes = new List<NotifyCollectionChangedAction>();
        view.CollectionChanged += (_, args) => changes.Add(args.Action);

        view.AddRange([3, 1]);

        Assert.Equal([4, 3, 1], view.Source);
        Assert.Equal([1, 3, 4], view);
        Assert.Equal([NotifyCollectionChangedAction.Reset], changes);
        Assert.Equal(4, view.CurrentItem);
    }

    /// <summary>
    /// Reconciles the selected item with the bound ComboBox after a projection change.
    /// </summary>
    /// <param name="excluded">The item to filter out, or null to reverse the sort.</param>
    /// <param name="expected">The item expected after the projection changes.</param>
    /// <param name="index">The expected position of the selected item.</param>
    [Theory]
    [InlineData("B", "C", 1)]
    [InlineData("C", "D", 2)]
    [InlineData(null, "C", 1)]
    public async Task ProjectionChange_BoundSelector_KeepsSelectionConsistent(string excluded, string expected, int index)
    {
        await using var ui = new HeadlessSession();
        await ui.Run(() =>
        {
            var view = new SortedCollectionView<string>(["A", "B", "C", "D"])
            {
                CurrentItem = "C"
            };
            var control = new ComboBox
            {
                ItemsSource = view
            };
            using var binding = control.Bind(
                ComboBox.SelectedItemProperty,
                new Binding(nameof(view.CurrentItem))
                {
                    Source = view,
                    Mode = BindingMode.TwoWay
                });
            var selections = new List<string>();
            view.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(view.CurrentItem))
                {
                    selections.Add(view.CurrentItem);
                }
            };

            if (excluded is null)
            {
                view.Comparer = Comparer<string>.Create((left, right) => string.CompareOrdinal(right, left));
            }
            else
            {
                view.Filter = item => item != excluded;
            }
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(expected, view.CurrentItem);
            Assert.Equal(index, view.CurrentPosition);
            Assert.Equal(expected, control.SelectedItem);
            Assert.Equal(index, control.SelectedIndex);
            Assert.All(selections, selection => Assert.Equal(expected, selection));
        });
    }

    /// <summary>
    /// Avoids resetting a bound list when its visible sequence is unchanged.
    /// </summary>
    [Fact]
    public void Refresh_UnchangedFilteredProjection_DoesNotPublishReset()
    {
        var source = new ObservableCollection<int>([1, 2, 3]);
        var view = new SortedCollectionView<int>(source)
        {
            Filter = item => item > 1
        };
        var changes = new List<NotifyCollectionChangedAction>();
        view.CollectionChanged += (_, args) => changes.Add(args.Action);

        view.Refresh();

        Assert.Empty(changes);
    }

    /// <summary>
    /// Selects the first item added through the non-generic list interface.
    /// </summary>
    [Fact]
    public void Add_MutableNonGenericList_UpdatesSelectedItem()
    {
        var view = new CollectionView<int>();
        var list = (IList)view;

        var index = list.Add(42);

        Assert.Equal(0, index);
        Assert.Equal(42, Assert.Single(view));
        Assert.Equal(42, view.CurrentItem);
    }

    /// <summary>
    /// Prevents a projected index from mutating the source list through a binding cast.
    /// </summary>
    [Fact]
    public void RemoveAt_SortedNonGenericList_ProtectsProjection()
    {
        var view = new SortedCollectionView<int>([1, 2]);
        var list = (IList)view;

        var act = () => list.RemoveAt(0);

        Assert.Throws<NotSupportedException>(act);
        Assert.Equal([1, 2], view.Source);
    }

    private sealed record Row(string Name);
}
