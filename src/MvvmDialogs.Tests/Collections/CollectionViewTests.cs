using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using HanumanInstitute.MvvmDialogs.Collections;

namespace HanumanInstitute.MvvmDialogs.Tests.Collections;

public class CollectionViewTests
{
    [Fact]
    public void Constructor_EditableView_CopiesObservableItems()
    {
        var source = new ObservableCollection<int>([1]);
        using var view = new CollectionView<int>(source);

        source.Add(2);

        Assert.Equal([1], view.ToArray());
    }

    [Fact]
    public void Move_EqualModels_PreservesSelectedInstance()
    {
        var first = new Row("same");
        var second = new Row("same");
        using var view = new CollectionView<Row>([first, second])
        {
            CurrentItem = second
        };
        var changes = new List<NotifyCollectionChangedEventArgs>();
        view.CollectionChanged += (_, args) => changes.Add(args);

        view.Move(1, 0);

        Assert.Equal(NotifyCollectionChangedAction.Move, Assert.Single(changes).Action);
        Assert.Same(second, view.CurrentItem);
        Assert.Equal(0, view.CurrentPosition);
    }

    [Fact]
    public void Remove_CurrentItem_SelectsNextThenPrevious()
    {
        using var view = new CollectionView<string>(["one", "two", "three"])
        {
            CurrentPosition = 1
        };
        var selected = new List<string?>();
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

        Assert.Equal(new string?[] { "three", "one", null }, selected);
        Assert.Equal(-1, view.CurrentPosition);
    }

    [Fact]
    public void Remove_SelectorWritesDuringNotification_ReappliesReplacementAfterReadback()
    {
        using var view = new CollectionView<string>(["one", "two", "three"]) { CurrentItem = "two" };
        var published = new List<string?>();
        view.CollectionChanged += (_, _) =>
        {
            view.CurrentItem = null;
            Assert.Null(view.CurrentItem);
            Assert.Equal(-1, view.CurrentPosition);
        };
        view.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(view.CurrentItem))
            {
                published.Add(view.CurrentItem);
            }
        };

        view.Remove("two");

        Assert.Equal("three", Assert.Single(published));
        Assert.Equal("three", view.CurrentItem);
        Assert.Equal(1, view.CurrentPosition);
    }

    [Fact]
    public void CurrentPosition_ValueTypeDefault_DistinguishesNoSelection()
    {
        using var collection = new CollectionView<int>([0, 1]);
        ICollectionView<int> view = collection;
        var position = view.CurrentPosition;

        view.CurrentPosition = -1;

        Assert.Equal(0, position);
        Assert.Equal(-1, view.CurrentPosition);
        Assert.Equal(0, view.CurrentItem);
    }

    [Fact]
    public void CurrentItem_SourceMutates_PreservesExplicitlyClearedSelection()
    {
        using var view = new CollectionView<int>([1, 2])
        {
            CurrentPosition = -1
        };

        view.Insert(0, 3);

        Assert.Equal(-1, view.CurrentPosition);
    }

    [Fact]
    public void AddRange_OwnSource_AppendsSnapshotWithOneNotification()
    {
        using var view = new CollectionView<int>([1, 2])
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
    public void Add_MutableNonGenericList_UpdatesSelectedItem()
    {
        using var view = new CollectionView<int>();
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

    private record Row(string Name);
}
