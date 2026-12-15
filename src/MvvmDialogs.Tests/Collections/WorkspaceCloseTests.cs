using System.Collections.ObjectModel;
using System.Collections.Specialized;
using HanumanInstitute.MvvmDialogs.Collections;

namespace HanumanInstitute.MvvmDialogs.Tests.Collections;

public class WorkspaceCloseTests
{
    [Fact]
    public void RequestClose_ReopenedDocument_ClosesTheCurrentOpening()
    {
        using var workspace = new WorkspaceCollectionView<FakeDocument>();
        var document = new FakeDocument();
        workspace.Add(document);
        document.Close();
        workspace.Add(document);

        document.Close();

        Assert.Empty(workspace.Source);
        Assert.Equal(2, document.Loads);
        Assert.Equal(2, document.Closes);
        Assert.Equal(2, document.Confirmations);
    }

    [Fact]
    public async Task RequestCloseAsync_PendingVeto_SharesRequestAndAllowsRetry()
    {
        using var workspace = new WorkspaceCollectionView<FakeDocument> { Filter = _ => false };
        var decision = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var document = new FakeDocument { CloseReply = decision.Task };
        workspace.Add(document);

        var pending = workspace.RequestCloseAsync(document);
        var duplicate = workspace.RequestCloseAsync(document);
        decision.SetResult(false);

        Assert.Same(pending, duplicate);
        Assert.False(await AwaitClose(pending));
        Assert.Same(document, Assert.Single(workspace.Source));
        Assert.Equal(1, document.Confirmations);

        document.CloseReply = null;
        Assert.True(await workspace.RequestCloseAsync(document));
        Assert.Empty(workspace.Source);
        Assert.Equal(1, document.Closes);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RequestCloseAsync_FailedConfirmation_AllowsRetry(bool canceled)
    {
        using var workspace = new WorkspaceCollectionView<FakeDocument>();
        var error = new InvalidOperationException("Confirmation failed.");
        var document = new FakeDocument
        {
            CloseReply = canceled ? Task.FromCanceled<bool>(new CancellationToken(true)) : Task.FromException<bool>(error)
        };
        workspace.Add(document);
        Func<Task> act = () => workspace.RequestCloseAsync(document);

        if (canceled)
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(act);
        }
        else
        {
            Assert.Same(error, await Assert.ThrowsAsync<InvalidOperationException>(act));
        }
        Assert.Same(document, Assert.Single(workspace.Source));

        document.CloseReply = null;
        Assert.True(await workspace.RequestCloseAsync(document));
    }

    [Fact]
    public async Task RequestCloseAsync_BoundItemVeto_PreservesTheSource()
    {
        var document = new FakeDocument { CloseReply = Task.FromResult(false) };
        var source = new ObservableCollection<FakeDocument>([document]);
        using var workspace = WorkspaceCollectionView<FakeDocument>.From(source);

        var closed = await workspace.RequestCloseAsync(document);

        Assert.False(closed);
        Assert.Same(document, Assert.Single(source));
        Assert.Equal(1, document.Confirmations);
        Assert.Equal(0, document.Closes);
    }

    [Fact]
    public async Task RequestCloseAsync_EqualItems_RemovesOnlyTheApprovedInstance()
    {
        var document = new FakeDocument();
        var source = new ObservableCollection<FakeDocument>([document, document]);
        using var workspace = WorkspaceCollectionView<FakeDocument>.From(source);

        var closed = await workspace.RequestCloseAsync(document);

        Assert.True(closed);
        Assert.Empty(source);
        Assert.Equal(1, document.Confirmations);
        Assert.Equal(1, document.Closes);
    }

    [Fact]
    public async Task RequestCloseAsync_ReaddedByOwner_EndsTheOldRequest()
    {
        var decision = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var document = new FakeDocument { CloseReply = decision.Task };
        var source = new ObservableCollection<FakeDocument>([document]);
        using var workspace = WorkspaceCollectionView<FakeDocument>.From(source);
        var pending = workspace.RequestCloseAsync(document);
        source.Remove(document);
        source.Add(document);

        decision.SetResult(true);

        Assert.False(await AwaitClose(pending));
        Assert.Same(document, Assert.Single(source));
        Assert.Equal(2, document.Loads);
        Assert.Equal(1, document.Closes);
    }

    [Fact]
    public async Task RequestCloseAllAsync_FilteredDocumentVetoes_StopsInManualOrder()
    {
        using var workspace = new WorkspaceCollectionView<FakeDocument> { Filter = x => x.Visible };
        var first = new FakeDocument();
        var hidden = new FakeDocument { Visible = false, CloseReply = Task.FromResult(false) };
        var last = new FakeDocument();
        workspace.AddRange([first, hidden, last]);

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
        using var workspace = new WorkspaceCollectionView<FakeDocument>();
        var decision = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = new FakeDocument { CloseReply = decision.Task };
        var later = new FakeDocument();
        workspace.Add(first);

        var close = workspace.RequestCloseAllAsync();
        workspace.Add(later);
        decision.SetResult(true);

        Assert.False(await AwaitClose(close));
        Assert.Same(later, Assert.Single(workspace.Source));
        Assert.Equal(1, first.Closes);
    }

    [Fact]
    public async Task RequestCloseAllAsync_ReorderingDuringConfirmation_KeepsOriginalRequest()
    {
        using var workspace = new WorkspaceCollectionView<FakeDocument>();
        var decision = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = new FakeDocument { CloseReply = decision.Task };
        var second = new FakeDocument();
        workspace.AddRange([first, second]);

        var close = workspace.RequestCloseAllAsync();
        workspace.Move(1, 0);
        decision.SetResult(true);

        Assert.True(await AwaitClose(close));
        Assert.Empty(workspace.Source);
        Assert.Equal(1, first.Closes);
        Assert.Equal(1, second.Closes);
    }

    [Fact]
    public async Task RequestCloseAllAsync_ItemRemovedByOwner_ClosesRemainingItems()
    {
        var decision = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = new FakeDocument { CloseReply = decision.Task };
        var second = new FakeDocument();
        var source = new ObservableCollection<FakeDocument>([first, second]);
        using var workspace = WorkspaceCollectionView<FakeDocument>.From(source);
        var pending = workspace.RequestCloseAllAsync();
        source.Remove(first);

        decision.SetResult(false);

        Assert.True(await AwaitClose(pending));
        Assert.Empty(source);
        Assert.Equal(1, second.Closes);
    }

    [Fact]
    public async Task Dispose_BoundWorkspace_ReleasesOpeningsAndPreservesTheSource()
    {
        var decision = new TaskCompletionSource<bool>();
        var document = new FakeDocument { CloseReply = decision.Task };
        var source = new ObservableCollection<FakeDocument>([document]);
        using var workspace = WorkspaceCollectionView<FakeDocument>.From(source);
        var changes = new List<NotifyCollectionChangedAction>();
        workspace.CollectionChanged += (_, args) => changes.Add(args.Action);
        Task<bool> pending;

        using (var context = new QueuedSynchronizationContext())
        {
            pending = workspace.RequestCloseAsync(document);
            workspace.Dispose();
            Assert.True(pending.IsCompleted);
            decision.SetResult(true);
            context.Drain();
        }

        Assert.False(await AwaitClose(pending));
        Assert.Empty(workspace);
        Assert.Empty(changes);
        Assert.Same(document, Assert.Single(source));
        Assert.Equal(1, document.Closes);
        var next = new FakeDocument();
        source.Add(next);
        Assert.Equal(0, next.Loads);
    }

    private static Task<bool> AwaitClose(Task<bool> close) =>
        close.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

    private class EquivalentDocument : FakeDocument
    {
        public override bool Equals(object? obj) => obj is EquivalentDocument;

        public override int GetHashCode() => 0;
    }
}
