using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Avalonia.Data;
using HanumanInstitute.MvvmDialogs.Collections;
// ReSharper disable RedundantCast

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

/// <summary>
/// Exercises the platform-neutral collection contracts through their public binding APIs.
/// </summary>
public class CollectionViewTests
{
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

    [Fact]
    public void CurrentItem_SourceMutates_PreservesExplicitlyClearedSelection()
    {
        var view = new CollectionView<int>([1, 2])
        {
            CurrentPosition = -1
        };

        view.Insert(0, 3);

        Assert.Equal(-1, view.CurrentPosition);
    }

    [Fact]
    public void Add_SortedAndFilteredItems_UpdatesOwnedSourceAndDisplay()
    {
        var view = new SortedCollectionView<int>([6, 2, 1])
        {
            Filter = x => x % 2 == 0,
            Comparer = Comparer<int>.Default
        };

        view.Add(4);

        Assert.Equal([2, 4, 6], view.ToArray());
        Assert.Equal([6, 2, 1, 4], view.Source);
        Assert.Equal(6, view.CurrentItem);
    }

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

    [Fact]
    public void Move_FilteredView_UsesSourceIndices()
    {
        var view = new SortedCollectionView<int>([2, 1, 4, 3])
        {
            Filter = x => x % 2 == 0
        };

        view.Move(0, 3);

        Assert.Equal([1, 4, 3, 2], view.Source);
        Assert.Equal([4, 2], view);
        Assert.Equal(2, view.CurrentItem);
        Assert.Equal(1, view.CurrentPosition);
    }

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

    [Fact]
    public void Refresh_ChangedPredicateState_ReevaluatesOwnedItems()
    {
        var minimum = 2;
        var view = new SortedCollectionView<int>([1, 2, 3])
        {
            Filter = x => x >= minimum
        };
        minimum = 3;

        view.Refresh();

        Assert.Equal([3], view.ToArray());
        Assert.Equal(3, view.CurrentItem);
    }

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

    [Fact]
    public void Remove_FilteredOutItem_RemovesItFromTheOwnedList()
    {
        var view = new SortedCollectionView<int>([1, 2])
        {
            Filter = x => x > 1
        };
        var changes = new List<NotifyCollectionChangedAction>();
        view.CollectionChanged += (_, args) => changes.Add(args.Action);

        var removed = view.Remove(1);

        Assert.True(removed);
        Assert.Equal([2], view.Source);
        Assert.Equal([2], view.ToArray());
        Assert.Empty(changes);
    }

    [Fact]
    public void AddRange_OwnSource_AppendsSnapshotWithOneNotification()
    {
        var view = new CollectionView<int>([1, 2])
        {
            CurrentPosition = 1
        };
        var changes = new List<NotifyCollectionChangedAction>();
        view.CollectionChanged += (_, args) => changes.Add(args.Action);

        view.AddRange(view.Source);

        Assert.Equal([1, 2, 1, 2], view.ToArray());
        Assert.Equal([NotifyCollectionChangedAction.Reset], changes);
        Assert.Equal(1, view.CurrentPosition);
    }

    [Fact]
    public void AddRange_SortedView_UpdatesDisplayOnce()
    {
        var view = new SortedCollectionView<int>([4])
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
                view.Comparer = Comparer<string>.Create((x, y) => string.CompareOrdinal(y, x));
            }
            else
            {
                view.Filter = x => x != excluded;
            }
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(expected, view.CurrentItem);
            Assert.Equal(index, view.CurrentPosition);
            Assert.Equal(expected, control.SelectedItem);
            Assert.Equal(index, control.SelectedIndex);
            Assert.All(selections, x => Assert.Equal(expected, x));
        });
    }

    [Fact]
    public void Refresh_UnchangedFilteredProjection_DoesNotPublishReset()
    {
        var source = new ObservableCollection<int>([1, 2, 3]);
        var view = new SortedCollectionView<int>(source)
        {
            Filter = x => x > 1
        };
        var changes = new List<NotifyCollectionChangedAction>();
        view.CollectionChanged += (_, args) => changes.Add(args.Action);

        view.Refresh();

        Assert.Empty(changes);
    }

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

    [Fact]
    public void Remove_EqualItemsInNonGenericList_RemovesRequestedInstance()
    {
        var first = new Row("same");
        var second = new Row("same");
        var source = new ObservableCollection<Row>([first, second]);
        using var view = CollectionView<Row>.From(source);
        var list = (IList)view;
        var index = list.IndexOf(second);

        list.Remove(second);

        Assert.Equal(1, index);
        Assert.Same(first, Assert.Single(source));
    }

    [Fact]
    public void RemoveAt_SortedNonGenericList_ProtectsProjection()
    {
        var view = new SortedCollectionView<int>([1, 2]);
        var list = (IList)view;

        var act = () => list.RemoveAt(0);

        Assert.Throws<NotSupportedException>(act);
        Assert.Equal([1, 2], view.Source);
    }

    [Fact]
    public void From_ReadOnlySource_FollowsTheOwner()
    {
        var owner = new ObservableCollection<int>([3, 1, 2]);
        var source = new ReadOnlyObservableCollection<int>(owner);
        var view = SortedCollectionView<int>.From(source);
        view.Comparer = Comparer<int>.Default;

        owner.Add(0);

        Assert.Same(source, view.Source);
        Assert.Equal([0, 1, 2, 3], view.ToArray());
        Assert.Equal(3, view.CurrentItem);
    }

    [Fact]
    public void Remove_SelectedItemInOwner_SelectsNextItem()
    {
        var owner = new ObservableCollection<string>(["a", "b", "c"]);
        var view = SortedCollectionView<string>.From(new ReadOnlyObservableCollection<string>(owner));
        view.CurrentItem = "b";

        owner.Remove("b");

        Assert.Equal("c", view.CurrentItem);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Dispose_ReadOnlySource_StopsFollowing(bool filtered)
    {
        var owner = new ObservableCollection<int>([1]);
        var view = SortedCollectionView<int>.From(new ReadOnlyObservableCollection<int>(owner));
        if (filtered)
        {
            view.Filter = _ => true;
        }
        var changes = 0;
        view.CollectionChanged += (_, _) => changes++;

        view.Dispose();
        owner.Add(2);

        Assert.Equal(0, changes);
        Assert.Empty(view);
        Assert.Empty(view.Source);
        Assert.Equal(-1, view.CurrentPosition);
    }

    [Fact]
    public void Dispose_ReadOnlySource_DetachesSilently()
    {
        var owner = new ObservableCollection<int>([1]);
        var source = new ReadOnlyObservableCollection<int>(owner);
        var view = SortedCollectionView<int>.From(source);
        var changes = new List<string>();
        view.PropertyChanged += (_, args) => changes.Add(args.PropertyName);

        view.Dispose();
        view.Dispose();

        Assert.Empty(changes);
        Assert.Empty(view.Source);
        Assert.Equal([1], source);
    }

    [Fact]
    public void Refresh_AfterFilterThrowsDuringSourceChange_ReconcilesItems()
    {
        var owner = new ObservableCollection<int>([1]);
        using var view = SortedCollectionView<int>.From(new ReadOnlyObservableCollection<int>(owner));
        var fail = true;
        view.Filter = x => x == 2 && fail ? throw new InvalidOperationException() : true;
        Assert.Throws<InvalidOperationException>(() => owner.Add(2));
        fail = false;

        view.Refresh();

        Assert.Equal([1, 2], view);
    }

    [Fact]
    public void Constructor_ReadOnlyCollection_CopiesRegardlessOfStaticType()
    {
        var owner = new ObservableCollection<int>([1]);
        var source = new ReadOnlyObservableCollection<int>(owner);
        var concrete = new SortedCollectionView<int>(source);
        var enumerable = new SortedCollectionView<int>((IEnumerable<int>)source);

        owner.Add(2);

        Assert.Equal([1], concrete);
        Assert.Equal([1], enumerable);
    }

    [Fact]
    public void Constructor_ObservableCollection_CopiesItems()
    {
        var owner = new ObservableCollection<int>([1]);
        var view = new SortedCollectionView<int>(owner);

        owner.Add(2);

        Assert.Equal([1], view.ToArray());
    }

    [Fact]
    public void Constructor_EditableView_CopiesObservableItems()
    {
        var source = new ObservableCollection<int>([1]);
        using var view = new CollectionView<int>(source);

        source.Add(2);

        Assert.Equal([1], view);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void From_ObservableSource_TracksSourceSelection(bool readOnly)
    {
        var owner = new ObservableCollection<int>([1, 2]);
        var readOnlySource = new ReadOnlyObservableCollection<int>(owner);
        using var view = readOnly ? CollectionView<int>.From(readOnlySource) : CollectionView<int>.From(owner);
        view.CurrentItem = 2;
        var changes = new List<NotifyCollectionChangedAction>();
        view.CollectionChanged += (_, args) => changes.Add(args.Action);

        owner.Move(1, 0);

        Assert.Same(readOnly ? (IReadOnlyList<int>)readOnlySource : owner, view.Source);
        Assert.Equal([NotifyCollectionChangedAction.Move], changes);
        Assert.Equal(2, view.CurrentItem);
        Assert.Equal(0, view.CurrentPosition);
    }

    [Fact]
    public void From_ReadOnlyObservableSource_ExposesReadOnlyListOperations()
    {
        var owner = new ObservableCollection<int>([1, 2]);
        using var view = CollectionView<int>.From(new ReadOnlyObservableCollection<int>(owner));
        IList list = view;
        var copy = new int[2];

        view.CopyTo(copy, 0);

        Assert.Equal([1, 2], copy);
        Assert.Equal(1, view.IndexOf(2));
        Assert.True(view.IsReadOnly);
        Assert.True(list.IsReadOnly);
        Assert.True(list.IsFixedSize);
        Assert.Equal(2, list[1]);
        Assert.Throws<NotSupportedException>(() => view[0] = 3);
        Assert.Throws<NotSupportedException>(() => view.Move(0, 1));
        Assert.Throws<NotSupportedException>(() => view.AddRange([3]));
        Assert.Throws<NotSupportedException>(() => list.Remove(1));
        Assert.Equal([1, 2], owner);
    }

    [Fact]
    public void AddRange_EditableView_WritesSnapshotToSource()
    {
        var source = new ObservableCollection<int>([1, 2]);
        using var view = CollectionView<int>.From(source);

        view.AddRange(view);

        Assert.Equal([1, 2, 1, 2], source);
    }

    [Fact]
    public void From_WritableSource_SharesEditsAndSelection()
    {
        var owner = new ObservableCollection<int>([3, 1, 2]);
        using var view = SortedCollectionView<int>.From(owner);
        view.CurrentItem = 3;
        view.Comparer = Comparer<int>.Default;
        owner.Remove(2);

        view.AddRange([5, 4]);

        Assert.Equal([3, 1, 5, 4], owner);
        Assert.Equal([1, 3, 4, 5], view);
        Assert.Equal(3, view.CurrentItem);
    }

    [Fact]
    public void Move_WritableSource_ForwardsOneMove()
    {
        var source = new ObservableCollection<int>([1, 2]);
        using var view = SortedCollectionView<int>.From(source);
        var changes = new List<NotifyCollectionChangedAction>();
        view.CollectionChanged += (_, args) => changes.Add(args.Action);

        view.Move(0, 1);

        Assert.Equal([2, 1], source);
        Assert.Equal([NotifyCollectionChangedAction.Move], changes);
        Assert.Equal(1, view.CurrentItem);
        Assert.Equal(1, view.CurrentPosition);
    }

    [Fact]
    public void Add_ReadOnlySource_RequiresTheOwner()
    {
        var owner = new ObservableCollection<int>([1]);
        using var view = SortedCollectionView<int>.From(new ReadOnlyObservableCollection<int>(owner));

        var act = () => view.Add(2);

        Assert.Throws<NotSupportedException>(act);
        Assert.Equal([1], owner);
    }

    [Fact]
    public void Dispose_WritableSource_ReleasesMembership()
    {
        var owner = new ObservableCollection<int>([1]);
        var view = SortedCollectionView<int>.From(owner);

        view.Dispose();

        Assert.Throws<ObjectDisposedException>(() => view.Add(2));
        owner.Add(2);
        Assert.Empty(view);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Dispose_ObservableSource_DetachesFromSource(bool readOnly)
    {
        var source = new ObservableCollection<int>([1]);
        var view = readOnly ? CollectionView<int>.From(new ReadOnlyObservableCollection<int>(source)) : CollectionView<int>.From(source);
        var changes = new List<NotifyCollectionChangedAction>();
        view.CollectionChanged += (_, args) => changes.Add(args.Action);

        view.Dispose();

        Assert.Empty(view);
        Assert.Equal(-1, view.CurrentPosition);
        Assert.Throws<ObjectDisposedException>(() => view.Add(2));
        source.Add(2);
        Assert.Empty(changes);
        Assert.Equal([1, 2], source);
    }

    [Fact]
    public void From_SourceReportsNoSender_UpdatesSelection()
    {
        var source = new SenderlessCollection();
        using var view = SortedCollectionView<int>.From(source);

        source.Add(1);

        Assert.Equal(1, view.CurrentItem);
    }

    [Fact]
    public void Dispose_DuringSourceDispatch_SkipsThePendingViewNotification()
    {
        var source = new ObservableCollection<int>([1]);
        SortedCollectionView<int> view = null;
        var changes = 0;
        source.CollectionChanged += DisposeView;
        view = SortedCollectionView<int>.From(source);
        view.CollectionChanged += (_, _) => changes++;
        void DisposeView(object sender, NotifyCollectionChangedEventArgs args) => view.Dispose();

        source.Add(2);

        Assert.Equal(0, changes);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void From_ListItemSource_NotifiesSelectedValue(bool readOnly)
    {
        var item = new ListItem<string>("old", "Old");
        var source = new ObservableCollection<ListItem<string>>([item]);
        var readOnlySource = new ReadOnlyObservableCollection<ListItem<string>>(source);
        using var view = readOnly ? ListItemCollectionView<string>.From(readOnlySource) : ListItemCollectionView<string>.From(source);
        var changes = new List<string>();
        view.PropertyChanged += (_, args) => changes.Add(args.PropertyName);

        item.Value = "new";

        Assert.Same(readOnly ? (IReadOnlyList<ListItem<string>>)readOnlySource : source, view.Source);
        Assert.Equal("new", view.SelectedValue);
        Assert.Equal([nameof(view.SelectedValue)], changes);
    }

    [Fact]
    public void SelectedValue_ReadOnlyListItemSource_SelectsMatchingChoice()
    {
        var first = new ListItem<string>("first", "First");
        var second = new ListItem<string>("second", "Second");
        var owner = new ObservableCollection<ListItem<string>>([first, second]);
        using var view = ListItemCollectionView<string>.From(new ReadOnlyObservableCollection<ListItem<string>>(owner));

        view.SelectedValue = "second";

        Assert.Same(second, view.CurrentItem);
        Assert.Equal(1, view.CurrentPosition);
        Assert.Throws<NotSupportedException>(() => view.Add("third", "Third"));
    }

    [Fact]
    public void SelectedItem_ValueChanges_NotifiesSelectedValue()
    {
        var item = new ListItem<string>("old", "Old");
        var view = new ListItemCollectionView<string>([item]);
        var changes = new List<string>();
        view.PropertyChanged += (_, args) => changes.Add(args.PropertyName);

        item.Value = "new";

        Assert.Equal("new", view.SelectedValue);
        Assert.Contains(nameof(view.SelectedValue), changes);
    }

    [Fact]
    public void SelectedItem_Changes_OldItemNoLongerNotifies()
    {
        var first = new ListItem<string>("a", "A");
        var second = new ListItem<string>("b", "B");
        var view = new ListItemCollectionView<string>([first, second]) { CurrentItem = second };
        var changes = new List<string>();
        view.PropertyChanged += (_, args) => changes.Add(args.PropertyName);

        first.Value = "changed";

        Assert.Empty(changes);
        Assert.Equal("b", view.SelectedValue);
    }

    [Fact]
    public void Dispose_ListItemView_DetachesFromSelectedItem()
    {
        var item = new ListItem<string>("old", "Old");
        var view = new ListItemCollectionView<string>([item]);
        var changes = new List<string>();
        view.PropertyChanged += (_, args) => changes.Add(args.PropertyName);
        view.Dispose();

        item.Value = "new";

        Assert.Empty(changes);
    }

    [Fact]
    public void Text_Changes_NotifiesItemBindings()
    {
        var item = new ListItem<string>("a", "A");
        var changes = new List<string>();
        item.PropertyChanged += (_, args) => changes.Add(args.PropertyName);

        item.Text = "New";

        Assert.Equal([nameof(item.Text)], changes);
    }

    private sealed class SenderlessCollection : ObservableCollection<int>
    {
        public override event NotifyCollectionChangedEventHandler CollectionChanged;

        protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs args) =>
            CollectionChanged?.Invoke(null, args);
    }

    private sealed record Row(string Name);
}
