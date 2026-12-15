using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using HanumanInstitute.MvvmDialogs.Collections;

namespace HanumanInstitute.MvvmDialogs.Tests.Collections;

public class SortedCollectionViewTests
{
    [Fact]
    public void Constructor_ReadOnlyCollection_CopiesItems()
    {
        var owner = new ObservableCollection<int>([1]);
        var source = new ReadOnlyObservableCollection<int>(owner);
        using var concrete = new SortedCollectionView<int>(source);
        using var view = new SortedCollectionView<int>(source);

        owner.Add(2);

        Assert.Equal([1], concrete.ToArray());
        Assert.Equal([1], view.ToArray());
    }

    [Fact]
    public void Add_SortedAndFilteredItems_UpdatesOwnedSourceAndDisplay()
    {
        using var view = new SortedCollectionView<int>([6, 2, 1])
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
        using var view = new SortedCollectionView<Row>(source)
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
        using var view = new SortedCollectionView<int>([2, 1, 4, 3])
        {
            Filter = x => x % 2 == 0
        };

        view.Move(0, 3);

        Assert.Equal([1, 4, 3, 2], view.Source);
        Assert.Equal([4, 2], view.ToArray());
        Assert.Equal(2, view.CurrentItem);
        Assert.Equal(1, view.CurrentPosition);
    }

    [Fact]
    public void Move_SortedView_ReordersEqualKeys()
    {
        var first = new Row("b");
        var lower = new Row("a");
        var last = new Row("b");
        using var view = new SortedCollectionView<Row>([first, lower, last])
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
        using var view = new SortedCollectionView<int>([1, 2, 3])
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
        using var view = new SortedCollectionView<int>([1, 2, 3])
        {
            Filter = x => x > 1
        };
        var previous = view.Filter;

        Action act = () => view.Filter = _ => throw new InvalidOperationException();

        Assert.Throws<InvalidOperationException>(act);
        Assert.Same(previous, view.Filter);
        Assert.Equal([2, 3], view.ToArray());
    }

    [Fact]
    public void Remove_FilteredOutItem_RemovesItFromTheOwnedList()
    {
        using var view = new SortedCollectionView<int>([1, 2])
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
    public void AddRange_SortedView_UpdatesDisplayOnce()
    {
        using var view = new SortedCollectionView<int>([4])
        {
            Comparer = Comparer<int>.Default
        };
        var changes = new List<NotifyCollectionChangedAction>();
        view.CollectionChanged += (_, args) => changes.Add(args.Action);

        view.AddRange([3, 1]);

        Assert.Equal([4, 3, 1], view.Source);
        Assert.Equal([1, 3, 4], view.ToArray());
        Assert.Equal([NotifyCollectionChangedAction.Reset], changes);
        Assert.Equal(4, view.CurrentItem);
    }

    [Fact]
    public void Refresh_UnchangedFilteredProjection_DoesNotPublishReset()
    {
        var source = new ObservableCollection<int>([1, 2, 3]);
        using var view = new SortedCollectionView<int>(source)
        {
            Filter = x => x > 1
        };
        var changes = new List<NotifyCollectionChangedAction>();
        view.CollectionChanged += (_, args) => changes.Add(args.Action);

        view.Refresh();

        Assert.Empty(changes);
    }

    [Fact]
    public void RemoveAt_SortedNonGenericList_ProtectsProjection()
    {
        using var view = new SortedCollectionView<int>([1, 2]);
        var list = (IList)view;

        Action act = () => list.RemoveAt(0);

        Assert.Throws<NotSupportedException>(act);
        Assert.Equal([1, 2], view.Source);
    }

    [Fact]
    public void From_ReadOnlySource_FollowsTheOwner()
    {
        var owner = new ObservableCollection<int>([3, 1, 2]);
        var source = new ReadOnlyObservableCollection<int>(owner);
        using var view = SortedCollectionView<int>.From(source);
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
        using var view = SortedCollectionView<string>.From(new ReadOnlyObservableCollection<string>(owner));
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
    public void Refresh_AfterFilterThrowsDuringSourceChange_ReconcilesItems()
    {
        var owner = new ObservableCollection<int>([1]);
        using var view = SortedCollectionView<int>.From(new ReadOnlyObservableCollection<int>(owner));
        var fail = true;
        view.Filter = x => x == 2 && fail ? throw new InvalidOperationException() : true;
        Assert.Throws<InvalidOperationException>(() => owner.Add(2));
        fail = false;

        view.Refresh();

        Assert.Equal([1, 2], view.ToArray());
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
        Assert.Equal([1, 3, 4, 5], view.ToArray());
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

        Action act = () => view.Add(2);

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
        SortedCollectionView<int>? view = null;
        var changes = 0;
        source.CollectionChanged += DisposeView;
        view = SortedCollectionView<int>.From(source);
        view.CollectionChanged += (_, _) => changes++;
        void DisposeView(object? sender, NotifyCollectionChangedEventArgs args) => view!.Dispose();

        source.Add(2);

        Assert.Equal(0, changes);
    }

    [Fact]
    public void Filter_Cleared_RestoresHiddenItemsInSortOrder()
    {
        using var view = new SortedCollectionView<int>([3, 2, 1])
        {
            Comparer = Comparer<int>.Default,
            Filter = x => x % 2 != 0
        };

        view.Filter = null;

        Assert.Equal([1, 2, 3], view.ToArray());
    }

    [Fact]
    public void Comparer_Cleared_RestoresSourceOrder()
    {
        using var view = new SortedCollectionView<int>([3, 2, 1])
        {
            Comparer = Comparer<int>.Default,
            CurrentItem = 2
        };

        view.Comparer = null;

        Assert.Equal([3, 2, 1], view.ToArray());
        Assert.Equal(1, view.CurrentPosition);
    }

    [Fact]
    public void Clear_FilteredView_RemovesHiddenItemsAndClearsSelection()
    {
        using var view = new SortedCollectionView<int>([1, 2])
        {
            Filter = x => x > 1
        };

        view.Clear();

        Assert.Empty(view.Source);
        Assert.Empty(view);
        Assert.Equal(-1, view.CurrentPosition);
    }

    [Fact]
    public void Refresh_ChangedComparerState_ReappliesDisplayOrder()
    {
        var direction = 1;
        using var view = new SortedCollectionView<int>([1, 2, 3])
        {
            Comparer = Comparer<int>.Create((x, y) => direction * x.CompareTo(y)),
            CurrentItem = 1
        };
        direction = -1;

        view.Refresh();

        Assert.Equal([3, 2, 1], view.ToArray());
        Assert.Equal(2, view.CurrentPosition);
    }


    private class SenderlessCollection : ObservableCollection<int>
    {
        public override event NotifyCollectionChangedEventHandler? CollectionChanged;

        protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs args) =>
            CollectionChanged?.Invoke(null, args);
    }

    private record Row(string Name);
}
