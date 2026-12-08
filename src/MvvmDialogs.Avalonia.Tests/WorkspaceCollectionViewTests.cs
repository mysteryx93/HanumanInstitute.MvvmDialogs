using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using HanumanInstitute.MvvmDialogs.Collections;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

/// <summary>
/// Verifies the lifecycle of an open item independently of a rendered editor.
/// </summary>
public class WorkspaceCollectionViewTests
{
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

    [Fact]
    public void Refresh_HiddenPanel_RemainsOpenAndCanBeRevealed()
    {
        var workspace = new WorkspaceCollectionView<Document>();
        var panel = new Document();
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
    public void Move_InvalidDestination_PreservesMembership()
    {
        var workspace = new WorkspaceCollectionView<Document>();
        var panel = new Document();
        workspace.Add(panel);

        var act = () => workspace.Move(0, 1);

        Assert.Throws<ArgumentOutOfRangeException>(act);
        Assert.Same(panel, Assert.Single(workspace.Source));
    }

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

    [Fact]
    public void Add_FilteredItem_LoadsImmediately()
    {
        var workspace = new WorkspaceCollectionView<Document>
        {
            Filter = x => x.Visible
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

    [Fact]
    public void AddRange_DuplicateAndHiddenItems_LoadsEachInstanceOnce()
    {
        IWorkspaceCollectionView<Document> workspace = new WorkspaceCollectionView<Document>
        {
            Filter = x => x.Visible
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
        Assert.All(workspace.Source, x => Assert.Equal(1, x.Loads));
        Assert.Same(first, workspace.CurrentItem);
    }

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
        workspace.Filter = x => x.Visible;
        hidden.Decision.SetResult(false);

        var closed = await workspace.RequestCloseAllAsync();

        Assert.False(closed);
        Assert.Equal([hidden, last], workspace.Source);
        Assert.Equal(1, first.Closes);
        Assert.Equal(1, hidden.Confirmations);
        Assert.Equal(0, last.Confirmations);
    }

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

    [Fact]
    public void From_PrepopulatedSource_LoadsEachInstance()
    {
        var document = new Document();
        var source = new ObservableCollection<Document>([document, document]);

        using var workspace = WorkspaceCollectionView<Document>.From(source);

        Assert.Equal(1, document.Loads);
        Assert.Same(document, workspace.CurrentItem);
    }

    [Fact]
    public void Add_ExternalHiddenItem_LoadsAlongsideTheSource()
    {
        var source = new ObservableCollection<Document>();
        using var workspace = WorkspaceCollectionView<Document>.From(source);
        var document = new Document();
        workspace.Filter = _ => false;

        source.Add(document);

        Assert.Empty(workspace);
        Assert.Same(document, Assert.Single(workspace.Source));
        Assert.Equal(1, document.Loads);
    }

    [Fact]
    public void Replace_ExternalItem_TransfersTheOpening()
    {
        var first = new Document();
        var next = new Document();
        var source = new ObservableCollection<Document>([first]);
        using var workspace = WorkspaceCollectionView<Document>.From(source);

        source[0] = next;

        Assert.Equal(1, first.Closes);
        Assert.Equal(0, first.Confirmations);
        Assert.Equal(1, next.Loads);
        Assert.Same(next, workspace.CurrentItem);
    }

    [Fact]
    public void Clear_ExternalReset_ClosesEachOpeningOnce()
    {
        var first = new Document();
        var second = new Document();
        var source = new ObservableCollection<Document>([first, second, first]);
        using var workspace = WorkspaceCollectionView<Document>.From(source);

        source.Clear();

        Assert.Empty(workspace);
        Assert.Equal(1, first.Closes);
        Assert.Equal(1, second.Closes);
    }

    [Fact]
    public void Move_BoundItem_UpdatesTheSourceAndPreservesTheOpening()
    {
        var first = new Document();
        var second = new Document();
        var source = new ObservableCollection<Document>([first, second]);
        using var workspace = WorkspaceCollectionView<Document>.From(source);

        workspace.Move(0, 1);

        Assert.Equal([second, first], source);
        Assert.Same(first, workspace.CurrentItem);
        Assert.Equal(1, first.Loads);
        Assert.Equal(0, first.Closes);
    }

    [Fact]
    public async Task RequestCloseAsync_BoundItemVeto_PreservesTheSource()
    {
        var document = new Document { Decision = new TaskCompletionSource<bool>() };
        var source = new ObservableCollection<Document>([document]);
        using var workspace = WorkspaceCollectionView<Document>.From(source);
        document.Decision.SetResult(false);

        var closed = await workspace.RequestCloseAsync(document);

        Assert.False(closed);
        Assert.Same(document, Assert.Single(source));
        Assert.Equal(0, document.Closes);
    }

    [Fact]
    public async Task RequestCloseAsync_BoundItemApproved_RemovesAllOccurrences()
    {
        var document = new Document();
        var source = new ObservableCollection<Document>([document, document]);
        using var workspace = WorkspaceCollectionView<Document>.From(source);

        var closed = await workspace.RequestCloseAsync(document);

        Assert.True(closed);
        Assert.Empty(source);
        Assert.Equal(1, document.Confirmations);
        Assert.Equal(1, document.Closes);
    }

    [Fact]
    public async Task RequestCloseAsync_ReaddedByOwner_EndsTheOldRequest()
    {
        var decision = new TaskCompletionSource<bool>();
        var document = new Document { Decision = decision };
        var source = new ObservableCollection<Document>([document]);
        using var workspace = WorkspaceCollectionView<Document>.From(source);
        var pending = workspace.RequestCloseAsync(document);
        source.Remove(document);
        source.Add(document);

        decision.SetResult(true);

        Assert.False(await pending);
        Assert.Same(document, Assert.Single(source));
        Assert.Equal(2, document.Loads);
        Assert.Equal(1, document.Closes);
    }

    [Fact]
    public async Task RequestCloseAllAsync_ItemRemovedByOwner_ClosesRemainingItems()
    {
        var decision = new TaskCompletionSource<bool>();
        var first = new Document { Decision = decision };
        var second = new Document();
        var source = new ObservableCollection<Document>([first, second]);
        using var workspace = WorkspaceCollectionView<Document>.From(source);
        var pending = workspace.RequestCloseAllAsync();
        source.Remove(first);

        decision.SetResult(false);

        Assert.True(await pending.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Empty(source);
        Assert.Equal(1, second.Closes);
    }

    [Fact]
    public void Add_BoundItemRequestsCloseOnLoad_RemovesItThroughTheSource()
    {
        var source = new ObservableCollection<Document>();
        source.CollectionChanged += (_, _) => { };
        using var workspace = WorkspaceCollectionView<Document>.From(source);
        var document = new Document { CloseOnLoad = true };

        workspace.Add(document);

        Assert.Empty(source);
        Assert.Equal(1, document.Loads);
        Assert.Equal(1, document.Closes);
    }

    [Fact]
    public async Task From_ExternallyAddedItemRequestsClose_RemovesItAfterTheNotification()
    {
        await using var ui = new HeadlessSession();
        await ui.Run(() =>
        {
            var source = new ObservableCollection<Document>();
            using var workspace = WorkspaceCollectionView<Document>.From(source);
            var changes = new List<NotifyCollectionChangedAction>();
            source.CollectionChanged += (_, args) => changes.Add(args.Action);
            var document = new Document { CloseOnLoad = true };

            source.Add(document);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal([NotifyCollectionChangedAction.Add, NotifyCollectionChangedAction.Remove], changes);
            Assert.Empty(source);
            Assert.Equal(1, document.Closes);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RequestCloseAsync_BackingSourceHandler_RemovesItemAfterNotification(bool subscribeFirst)
    {
        await using var ui = new HeadlessSession();
        await ui.Run(async () =>
        {
            var document = new Document();
            var next = new Document();
            var source = new ObservableCollection<Document>([document]);
            WorkspaceCollectionView<Document> workspace = null;
            Task<bool> close = null;
            if (subscribeFirst)
            {
                source.CollectionChanged += CloseOnAdd;
            }
            using var view = WorkspaceCollectionView<Document>.From(source);
            workspace = view;
            if (!subscribeFirst)
            {
                source.CollectionChanged += CloseOnAdd;
            }

            source.Add(next);
            Dispatcher.UIThread.RunJobs();

            Assert.True(await close.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
            Assert.Same(next, Assert.Single(source));

            void CloseOnAdd(object sender, NotifyCollectionChangedEventArgs args)
            {
                if (args.Action == NotifyCollectionChangedAction.Add)
                {
                    close = workspace.RequestCloseAsync(document);
                }
            }
        });
    }

    [Fact]
    public async Task RequestCloseAsync_OwnedSourceHandler_RemovesItemAfterNotification()
    {
        await using var ui = new HeadlessSession();
        await ui.Run(async () =>
        {
            var document = new Document();
            var next = new Document();
            using var workspace = new WorkspaceCollectionView<Document>();
            workspace.Add(document);
            var source = Assert.IsAssignableFrom<INotifyCollectionChanged>(workspace.Source);
            Task<bool> close = null;
            source.CollectionChanged += (_, args) =>
            {
                if (args.Action == NotifyCollectionChangedAction.Add)
                {
                    close = workspace.RequestCloseAsync(document);
                }
            };

            workspace.Add(next);
            Dispatcher.UIThread.RunJobs();

            Assert.True(await close.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
            Assert.Same(next, Assert.Single(workspace));
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RequestCloseAsync_ApprovalDuringNotification_RemovesTheApprovedItem(bool backingSource)
    {
        await using var ui = new HeadlessSession();
        await ui.Run(async () =>
        {
            var decision = new TaskCompletionSource<bool>();
            var document = new Document { Decision = decision };
            var next = new Document();
            var source = new ObservableCollection<Document>([document]);
            using var workspace = WorkspaceCollectionView<Document>.From(source);
            var pending = workspace.RequestCloseAsync(document);
            Dispatcher.UIThread.RunJobs();
            if (backingSource)
            {
                source.CollectionChanged += ApproveOnAdd;
            }
            else
            {
                workspace.CollectionChanged += ApproveOnAdd;
                source.CollectionChanged += (_, _) => { };
            }

            source.Add(next);
            Dispatcher.UIThread.RunJobs();

            Assert.True(await pending.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
            Assert.Same(next, Assert.Single(source));

            void ApproveOnAdd(object sender, NotifyCollectionChangedEventArgs args)
            {
                if (args.Action == NotifyCollectionChangedAction.Add)
                {
                    decision.SetResult(true);
                }
            }
        });
    }

    [Fact]
    public void From_CloseCallbacksFailOnReset_RunsAllCallbacksAndReportsFirstFailure()
    {
        var first = new InvalidOperationException("First close callback failed.");
        var second = new InvalidOperationException("Second close callback failed.");
        var documents = new[] { new Document { CloseFailure = first }, new Document { CloseFailure = second } };
        var source = new ObservableCollection<Document>(documents);
        using var workspace = WorkspaceCollectionView<Document>.From(source);

        var clear = () => source.Clear();

        Assert.Same(first, Assert.Throws<InvalidOperationException>(clear));
        Assert.All(documents, x => Assert.Equal(1, x.Closes));
        Assert.Empty(workspace);
    }

    [Fact]
    public async Task Dispose_BoundWorkspace_ReleasesOpeningsAndPreservesTheSource()
    {
        var decision = new TaskCompletionSource<bool>();
        var document = new Document { Decision = decision };
        var next = new Document();
        var source = new ObservableCollection<Document>([document]);
        var workspace = WorkspaceCollectionView<Document>.From(source);
        var pending = workspace.RequestCloseAsync(document);
        var changes = new List<NotifyCollectionChangedAction>();
        workspace.CollectionChanged += (_, args) => changes.Add(args.Action);

        workspace.Dispose();

        Assert.False(await pending.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Empty(workspace);
        Assert.Empty(changes);
        Assert.Same(document, Assert.Single(source));
        Assert.Equal(1, document.Closes);
        source.Add(next);
        decision.SetResult(true);
        Assert.Equal(0, next.Loads);
        Assert.Equal([document, next], source);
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

        internal bool CloseOnLoad { get; set; }

        internal Exception CloseFailure { get; set; }

        // Gets or sets the pending answer to a close request.
        internal TaskCompletionSource<bool> Decision { get; set; }

                public event EventHandler RequestClose;

                public event EventHandler RequestActivate;

        // Raises the document's close request.
        internal void Close() => RequestClose?.Invoke(this, EventArgs.Empty);

        // Raises the document's activation request.
        internal void Activate() => RequestActivate?.Invoke(this, EventArgs.Empty);

        public void OnClosed()
        {
            Closes++;
            if (CloseFailure != null)
            {
                throw CloseFailure;
            }
        }

        // The test configures loading to fail.
        public void OnLoaded()
        {
            if (FailLoad)
            {
                throw new InvalidOperationException("Loading failed.");
            }
            Loads++;
            if (CloseOnLoad)
            {
                Close();
            }
        }

                public void OnClosing(CancelEventArgs e)
        {
            Confirmations++;
            e.Cancel = Decision != null;
        }

                public async Task OnClosingAsync(CancelEventArgs e) => e.Cancel = !await Decision.Task;
    }
}
