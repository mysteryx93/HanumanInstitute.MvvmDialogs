using System.Collections;
using System.Collections.Specialized;
using HanumanInstitute.MvvmDialogs.Collections;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

/// <summary>
/// Verifies the lifecycle of an open item independently of a rendered editor.
/// </summary>
public class WorkspaceCollectionViewTests
{
    /// <summary>
    /// Requires callers to use the close path to remove a ViewModel.
    /// </summary>
    [Fact]
    public void Clear_Source_PreservesMembership()
    {
        var workspace = new WorkspaceCollectionView<Document>();
        var document = new Document();
        workspace.Add(document);
        var items = (IList)workspace.Source;

        var clear = () => items.Clear();

        Assert.Throws<NotSupportedException>(clear);
        Assert.Same(document, Assert.Single(workspace.Source));
        Assert.Equal(0, document.Closes);
    }

    /// <summary>
    /// Reorders a selected document within the same opening.
    /// </summary>
    [Fact]
    public void Move_SelectedDocument_PublishesOneMoveAndKeepsItActive()
    {
        IWorkspaceCollectionView<Document> workspace = new WorkspaceCollectionView<Document>();
        var first = new Document();
        var second = new Document();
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

    /// <summary>
    /// Keeps a filtered-out panel open until an explicit close request.
    /// </summary>
    [Fact]
    public void Refresh_HiddenPanel_RemainsOpenAndCanBeRevealed()
    {
        var workspace = new WorkspaceCollectionView<Document>();
        var panel = new Document();
        workspace.Add(panel);
        workspace.Filter = item => item.Visible;
        panel.Visible = false;

        workspace.Refresh();

        Assert.Empty(workspace);
        Assert.Same(panel, Assert.Single(workspace.Source));
        Assert.Equal(0, panel.Closes);
        workspace.Filter = null;
        Assert.Same(panel, workspace.CurrentItem);
        Assert.Equal(1, panel.Loads);
    }

    /// <summary>
    /// Preserves all open items when the move is outside the list.
    /// </summary>
    [Fact]
    public void Move_InvalidDestination_PreservesMembership()
    {
        var workspace = new WorkspaceCollectionView<Document>();
        var panel = new Document();
        workspace.Add(panel);

        var act = () => workspace.Move(0, 1);

        Assert.Throws<ArgumentOutOfRangeException>(act);
        Assert.Same(panel, Assert.Single(workspace.Source));
    }

    /// <summary>
    /// Keeps the current selection when another visible item is added.
    /// </summary>
    [Fact]
    public void Add_SecondVisibleItem_PreservesSelection()
    {
        var workspace = new WorkspaceCollectionView<Document>();
        var first = new Document();
        var second = new Document();
        workspace.Add(first);

        workspace.Add(second);

        Assert.Same(first, workspace.CurrentItem);
    }

    /// <summary>
    /// Keeps membership, selection, and load state when an instance is added again.
    /// </summary>
    [Fact]
    public void Add_ExistingItem_HasNoEffect()
    {
        var workspace = new WorkspaceCollectionView<Document>();
        var first = new Document();
        var second = new Document();
        workspace.Add(first);
        workspace.Add(second);

        workspace.Add(second);

        Assert.Equal([first, second], workspace.Source);
        Assert.Same(first, workspace.CurrentItem);
        Assert.Equal(1, second.Loads);
    }

    /// <summary>
    /// Loads an item immediately when it joins a workspace whose filter hides it.
    /// </summary>
    [Fact]
    public void Add_FilteredItem_LoadsImmediately()
    {
        var workspace = new WorkspaceCollectionView<Document>
        {
            Filter = item => item.Visible
        };
        var panel = new Document
        {
            Visible = false
        };

        workspace.Add(panel);

        Assert.Empty(workspace);
        Assert.Same(panel, Assert.Single(workspace.Source));
        Assert.Equal(1, panel.Loads);
    }

    /// <summary>
    /// Loads each new instance once, including filtered-out items.
    /// </summary>
    [Fact]
    public void AddRange_DuplicateAndHiddenItems_LoadsEachInstanceOnce()
    {
        IWorkspaceCollectionView<Document> workspace = new WorkspaceCollectionView<Document>
        {
            Filter = item => item.Visible
        };
        var first = new Document();
        var hidden = new Document
        {
            Visible = false
        };
        var last = new Document();
        workspace.Add(first);

        workspace.AddRange([first, hidden, last, hidden]);

        Assert.Equal([first, hidden, last], workspace.Source);
        Assert.Equal([first, last], workspace);
        Assert.All(workspace.Source, item => Assert.Equal(1, item.Loads));
        Assert.Same(first, workspace.CurrentItem);
    }

    /// <summary>
    /// Retains successful additions and rolls back the item whose load failed.
    /// </summary>
    [Fact]
    public void AddRange_FailedLoad_KeepsSuccessfulAdditions()
    {
        var workspace = new WorkspaceCollectionView<Document>();
        var first = new Document();
        var failing = new Document
        {
            FailLoad = true
        };
        var last = new Document();

        var act = () => workspace.AddRange([first, failing, last]);

        Assert.Throws<InvalidOperationException>(act);
        Assert.Same(first, Assert.Single(workspace.Source));
        Assert.Equal(1, first.Loads);
        Assert.Equal(0, failing.Closes);
        Assert.Equal(0, last.Loads);
    }

    /// <summary>
    /// Shares one confirmation between overlapping close requests and permits a later retry.
    /// </summary>
    [Fact]
    public async Task RequestCloseAsync_PendingVeto_SharesRequestAndAllowsRetry()
    {
        var workspace = new WorkspaceCollectionView<Document>();
        var panel = new Document
        {
            Decision = new TaskCompletionSource<bool>()
        };
        workspace.Add(panel);
        workspace.Filter = _ => false;

        var first = workspace.RequestCloseAsync(panel);
        var second = workspace.RequestCloseAsync(panel);
        panel.Decision.SetResult(false);

        Assert.Same(first, second);
        Assert.False(await first);
        Assert.Same(panel, Assert.Single(workspace.Source));
        Assert.Equal(1, panel.Confirmations);
        panel.Decision = null;
        Assert.True(await workspace.RequestCloseAsync(panel));
        Assert.Empty(workspace.Source);
        Assert.Equal(1, panel.Closes);
    }

    /// <summary>
    /// Leaves the item available for another request when its confirmation throws.
    /// </summary>
    [Fact]
    public async Task RequestCloseAsync_FailingConfirmation_ReleasesPendingRequest()
    {
        var workspace = new WorkspaceCollectionView<Document>();
        var error = new InvalidOperationException("Confirmation failed.");
        var panel = new Document
        {
            Decision = new TaskCompletionSource<bool>()
        };
        workspace.Add(panel);
        panel.Decision.SetException(error);

        var act = () => workspace.RequestCloseAsync(panel);

        Assert.Same(error, await Assert.ThrowsAsync<InvalidOperationException>(act));
        Assert.Same(panel, Assert.Single(workspace.Source));
        panel.Decision = null;
        Assert.True(await workspace.RequestCloseAsync(panel));
    }

    /// <summary>
    /// Honors a hidden document’s veto at its position in the open list.
    /// </summary>
    [Fact]
    public async Task RequestCloseAllAsync_FilteredDocumentVetoes_StopsInManualOrder()
    {
        var workspace = new WorkspaceCollectionView<Document>();
        var first = new Document();
        var hidden = new Document
        {
            Visible = false,
            Decision = new TaskCompletionSource<bool>()
        };
        var last = new Document();
        workspace.Add(first);
        workspace.Add(hidden);
        workspace.Add(last);
        workspace.Filter = item => item.Visible;
        hidden.Decision.SetResult(false);

        var closed = await workspace.RequestCloseAllAsync();

        Assert.False(closed);
        Assert.Equal([hidden, last], workspace.Source);
        Assert.Equal(1, first.Closes);
        Assert.Equal(1, hidden.Confirmations);
        Assert.Equal(0, last.Confirmations);
    }

    /// <summary>
    /// Leaves a new opening outside the active close request.
    /// </summary>
    [Fact]
    public async Task RequestCloseAllAsync_ItemOpensDuringConfirmation_LeavesItOpen()
    {
        var workspace = new WorkspaceCollectionView<Document>();
        var first = new Document
        {
            Decision = new TaskCompletionSource<bool>()
        };
        var later = new Document();
        workspace.Add(first);

        var close = workspace.RequestCloseAllAsync();
        workspace.Add(later);
        first.Decision.SetResult(true);
        var closed = await close;

        Assert.False(closed);
        Assert.Same(later, Assert.Single(workspace.Source));
        Assert.Equal(1, first.Closes);
    }

    /// <summary>
    /// Keeps the close request active when the open items are reordered.
    /// </summary>
    [Fact]
    public async Task RequestCloseAllAsync_ReorderingDuringConfirmation_KeepsOriginalRequest()
    {
        var workspace = new WorkspaceCollectionView<Document>();
        var first = new Document
        {
            Decision = new TaskCompletionSource<bool>()
        };
        var second = new Document();
        workspace.Add(first);
        workspace.Add(second);

        var close = workspace.RequestCloseAllAsync();
        workspace.Move(1, 0);
        first.Decision.SetResult(true);
        var closed = await close;

        Assert.True(closed);
        Assert.Empty(workspace.Source);
        Assert.Equal(1, first.Closes);
        Assert.Equal(1, second.Closes);
    }

    /// <summary>
    /// Releases the failed opening and permits another attempt.
    /// </summary>
    [Fact]
    public async Task Add_FailedLoad_RollsBackAndAllowsRetry()
    {
        var workspace = new WorkspaceCollectionView<Document>();
        var panel = new Document
        {
            FailLoad = true
        };

        var act = () => workspace.Add(panel);

        Assert.Throws<InvalidOperationException>(act);
        Assert.Empty(workspace.Source);
        Assert.False(await workspace.RequestCloseAsync(panel));
        panel.FailLoad = false;
        workspace.Add(panel);
        Assert.True(await workspace.RequestCloseAsync(panel));
        Assert.Equal(1, panel.Closes);
    }

    /// <summary>
    /// Attaches activation and close handlers to each opening once.
    /// </summary>
    [Fact]
    public void RequestClose_ModelEvents_ApplyOnlyToCurrentOpening()
    {
        var workspace = new WorkspaceCollectionView<Document>();
        var document = new Document();
        var other = new Document();
        workspace.Add(document);
        workspace.Add(other);
        workspace.CurrentItem = other;
        document.Activate();
        var activated = workspace.CurrentItem;

        document.Close();
        workspace.Add(document);
        document.Close();

        Assert.Same(document, activated);
        Assert.Single(workspace.Source);
        Assert.Equal(2, document.Loads);
        Assert.Equal(2, document.Closes);
    }

    private sealed class Document : ReactiveObject, IViewLoaded, IViewClosing, IViewClosed, IActivable, ICloseable
    {
        // Gets the number of successful load callbacks.
        internal int Loads { get; private set; }

        // Gets the number of completed close callbacks.
        internal int Closes { get; private set; }

        // Gets the number of close decisions requested.
        internal int Confirmations { get; private set; }

        // Gets or sets whether the item passes the test filter.
        internal bool Visible { get; set; } = true;

        // Gets or sets whether the load callback throws.
        internal bool FailLoad { get; set; }

        // Gets or sets the pending answer to a close request.
        internal TaskCompletionSource<bool> Decision { get; set; }

                public event EventHandler RequestClose;

                public event EventHandler RequestActivate;

        // Raises the document's close request.
        internal void Close() => RequestClose?.Invoke(this, EventArgs.Empty);

        // Raises the document's activation request.
        internal void Activate() => RequestActivate?.Invoke(this, EventArgs.Empty);

                public void OnClosed() => Closes++;

        // The test configures loading to fail.
        public void OnLoaded()
        {
            if (FailLoad)
            {
                throw new InvalidOperationException("Loading failed.");
            }
            Loads++;
        }

                public void OnClosing(CancelEventArgs e)
        {
            Confirmations++;
            e.Cancel = Decision != null;
        }

                public async Task OnClosingAsync(CancelEventArgs e) => e.Cancel = !await Decision.Task;
    }
}
