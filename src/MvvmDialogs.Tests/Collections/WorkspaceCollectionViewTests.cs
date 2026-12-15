using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using HanumanInstitute.MvvmDialogs.Collections;

namespace HanumanInstitute.MvvmDialogs.Tests.Collections;

public class WorkspaceCollectionViewTests
{
    [Fact]
    public void Add_SecondVisibleItem_PreservesSelection()
    {
        using var workspace = new WorkspaceCollectionView<FakeDocument>();
        var first = new FakeDocument();
        var second = new FakeDocument();
        workspace.Add(first);

        workspace.Add(second);

        Assert.Same(first, workspace.CurrentItem);
    }

    [Fact]
    public void Add_FilteredItem_LoadsImmediately()
    {
        using var workspace = new WorkspaceCollectionView<FakeDocument>
        {
            Filter = x => x.Visible
        };
        var panel = new FakeDocument
        {
            Visible = false
        };

        workspace.Add(panel);

        Assert.Empty(workspace);
        Assert.Same(panel, Assert.Single(workspace.Source));
        Assert.Equal(1, panel.Loads);
    }

    [Fact]
    public void AddRange_DuplicateAndHiddenItems_LoadsEachInstanceOnce()
    {
        using var workspace = new WorkspaceCollectionView<FakeDocument>
        {
            Filter = x => x.Visible
        };
        var first = new FakeDocument();
        var hidden = new FakeDocument
        {
            Visible = false
        };
        var last = new FakeDocument();
        workspace.Add(first);

        workspace.AddRange([first, hidden, last, hidden]);

        Assert.Equal([first, hidden, last], workspace.Source);
        Assert.Equal([first, last], workspace.ToArray());
        Assert.All(workspace.Source, x => Assert.Equal(1, x.Loads));
        Assert.Same(first, workspace.CurrentItem);
    }

    [Fact]
    public void AddRange_FailedLoad_KeepsSuccessfulAdditions()
    {
        using var workspace = new WorkspaceCollectionView<FakeDocument>();
        var first = new FakeDocument();
        var failing = new FakeDocument
        {
            FailLoad = true
        };
        var last = new FakeDocument();

        Action act = () => workspace.AddRange([first, failing, last]);

        Assert.Throws<InvalidOperationException>(act);
        Assert.Same(first, Assert.Single(workspace.Source));
        Assert.Equal(1, first.Loads);
        Assert.Equal(0, failing.Closes);
        Assert.Equal(0, last.Loads);
    }

    [Fact]
    public async Task Add_FailedLoad_RollsBackAndAllowsRetry()
    {
        using var workspace = new WorkspaceCollectionView<FakeDocument>();
        var panel = new FakeDocument
        {
            FailLoad = true
        };

        Action act = () => workspace.Add(panel);

        Assert.Throws<InvalidOperationException>(act);
        Assert.Empty(workspace.Source);
        Assert.False(await workspace.RequestCloseAsync(panel));
        panel.FailLoad = false;
        workspace.Add(panel);
        Assert.True(await workspace.RequestCloseAsync(panel));
        Assert.Equal(1, panel.Closes);
    }

    [Fact]
    public void Refresh_HiddenPanel_RemainsOpenAndCanBeRevealed()
    {
        using var workspace = new WorkspaceCollectionView<FakeDocument>();
        var panel = new FakeDocument();
        workspace.Add(panel);
        workspace.Filter = x => x.Visible;
        panel.Visible = false;

        workspace.Refresh();

        Assert.Empty(workspace);
        Assert.Same(panel, Assert.Single(workspace.Source));
        Assert.Equal(0, panel.Closes);
        workspace.Filter = null;
        Assert.Same(panel, workspace.CurrentItem);
        Assert.Equal(1, panel.Loads);
    }

    [Fact]
    public void Clear_Source_PreservesMembership()
    {
        using var workspace = new WorkspaceCollectionView<FakeDocument>();
        var document = new FakeDocument();
        workspace.Add(document);
        var items = (IList)workspace.Source;

        Action clear = () => items.Clear();

        Assert.Throws<NotSupportedException>(clear);
        Assert.Same(document, Assert.Single(workspace.Source));
        Assert.Equal(0, document.Closes);
    }

    [Fact]
    public void Move_InvalidDestination_PreservesMembership()
    {
        using var workspace = new WorkspaceCollectionView<FakeDocument>();
        var panel = new FakeDocument();
        workspace.Add(panel);

        Action act = () => workspace.Move(0, 1);

        Assert.Throws<ArgumentOutOfRangeException>(act);
        Assert.Same(panel, Assert.Single(workspace.Source));
    }

    [Fact]
    public void Move_SelectedDocument_PublishesOneMoveAndKeepsItActive()
    {
        using var workspace = new WorkspaceCollectionView<FakeDocument>();
        var first = new FakeDocument();
        var second = new FakeDocument();
        workspace.Add(first);
        workspace.Add(second);
        workspace.CurrentItem = first;
        var changes = new List<NotifyCollectionChangedAction>();
        workspace.CollectionChanged += (_, e) => changes.Add(e.Action);

        workspace.Move(0, 1);

        Assert.Equal([NotifyCollectionChangedAction.Move], changes);
        Assert.Same(first, workspace.CurrentItem);
        Assert.Equal(1, workspace.CurrentPosition);
        Assert.Equal([second, first], workspace.Source);
        Assert.Equal(1, first.Loads);
        Assert.Equal(0, first.Closes);
    }

    [Fact]
    public void From_PrepopulatedSource_LoadsEachInstance()
    {
        var document = new FakeDocument();
        var source = new ObservableCollection<FakeDocument>([document, document]);

        using var workspace = WorkspaceCollectionView<FakeDocument>.From(source);

        Assert.Equal(1, document.Loads);
        Assert.Same(document, workspace.CurrentItem);
    }

    [Fact]
    public void Add_ExternalHiddenItem_LoadsAlongsideTheSource()
    {
        var source = new ObservableCollection<FakeDocument>();
        using var workspace = WorkspaceCollectionView<FakeDocument>.From(source);
        var document = new FakeDocument();
        workspace.Filter = _ => false;

        source.Add(document);

        Assert.Empty(workspace);
        Assert.Same(document, Assert.Single(workspace.Source));
        Assert.Equal(1, document.Loads);
    }

    [Fact]
    public void Replace_ExternalItem_TransfersTheOpening()
    {
        var first = new FakeDocument();
        var next = new FakeDocument();
        var source = new ObservableCollection<FakeDocument>([first]);
        using var workspace = WorkspaceCollectionView<FakeDocument>.From(source);

        source[0] = next;

        Assert.Equal(1, first.Closes);
        Assert.Equal(0, first.Confirmations);
        Assert.Equal(1, next.Loads);
        Assert.Same(next, workspace.CurrentItem);
    }

    [Fact]
    public void Clear_ExternalReset_ClosesEachOpeningOnce()
    {
        var first = new FakeDocument();
        var second = new FakeDocument();
        var source = new ObservableCollection<FakeDocument>([first, second, first]);
        using var workspace = WorkspaceCollectionView<FakeDocument>.From(source);

        source.Clear();

        Assert.Empty(workspace);
        Assert.Equal(1, first.Closes);
        Assert.Equal(1, second.Closes);
    }

    [Fact]
    public void Move_BoundItem_UpdatesTheSourceAndPreservesTheOpening()
    {
        var first = new FakeDocument();
        var second = new FakeDocument();
        var source = new ObservableCollection<FakeDocument>([first, second]);
        using var workspace = WorkspaceCollectionView<FakeDocument>.From(source);

        workspace.Move(0, 1);

        Assert.Equal([second, first], source);
        Assert.Same(first, workspace.CurrentItem);
        Assert.Equal(1, first.Loads);
        Assert.Equal(0, first.Closes);
    }

    [Fact]
    public void Add_BoundItemRequestsCloseOnLoad_RemovesItThroughTheSource()
    {
        var source = new ObservableCollection<FakeDocument>();
        source.CollectionChanged += (_, _) => { };
        using var workspace = WorkspaceCollectionView<FakeDocument>.From(source);
        var document = new FakeDocument { CloseOnLoad = true };

        workspace.Add(document);

        Assert.Empty(source);
        Assert.Equal(1, document.Loads);
        Assert.Equal(1, document.Closes);
    }

    [Fact]
    public void From_CloseCallbacksFailOnReset_RunsAllCallbacksAndReportsFirstFailure()
    {
        var first = new InvalidOperationException("First close callback failed.");
        var second = new InvalidOperationException("Second close callback failed.");
        var documents = new[] { new FakeDocument { CloseFailure = first }, new FakeDocument { CloseFailure = second } };
        var source = new ObservableCollection<FakeDocument>(documents);
        using var workspace = WorkspaceCollectionView<FakeDocument>.From(source);

        Action clear = () => source.Clear();

        Assert.Same(first, Assert.Throws<InvalidOperationException>(clear));
        Assert.All(documents, x => Assert.Equal(1, x.Closes));
        Assert.Empty(workspace);
    }

    [Fact]
    public void RequestActivate_OpenDocument_SelectsIt()
    {
        using var workspace = new WorkspaceCollectionView<FakeDocument>();
        var first = new FakeDocument();
        var next = new FakeDocument();
        workspace.AddRange([first, next]);

        next.Activate();

        Assert.Same(next, workspace.CurrentItem);
    }
}
