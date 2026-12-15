using System.Collections.ObjectModel;
using System.Collections.Specialized;
using HanumanInstitute.MvvmDialogs.Collections;

namespace HanumanInstitute.MvvmDialogs.Tests.Collections;

public class WorkspaceCloseNotificationTests
{
    [Fact]
    public void Add_ExternalItemRequestsCloseOnLoad_RemovesItAfterNotification()
    {
        using var context = new QueuedSynchronizationContext();
        var source = new ObservableCollection<FakeDocument>();
        using var workspace = WorkspaceCollectionView<FakeDocument>.From(source);
        var changes = new List<NotifyCollectionChangedAction>();
        source.CollectionChanged += (_, args) => changes.Add(args.Action);
        var document = new FakeDocument { CloseOnLoad = true };

        source.Add(document);
        Assert.Same(document, Assert.Single(source));
        context.Drain();

        Assert.Equal([NotifyCollectionChangedAction.Add, NotifyCollectionChangedAction.Remove], changes);
        Assert.Empty(source);
        Assert.Equal(1, document.Closes);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RequestCloseAsync_BackingSourceHandler_DefersRemoval(bool subscribeFirst)
    {
        using var context = new QueuedSynchronizationContext();
        var document = new FakeDocument();
        var next = new FakeDocument();
        var source = new ObservableCollection<FakeDocument>([document]);
        WorkspaceCollectionView<FakeDocument>? workspace = null;
        Task<bool>? close = null;
        if (subscribeFirst)
        {
            source.CollectionChanged += CloseOnAdd;
        }
        using var view = WorkspaceCollectionView<FakeDocument>.From(source);
        workspace = view;
        if (!subscribeFirst)
        {
            source.CollectionChanged += CloseOnAdd;
        }

        source.Add(next);
        Assert.NotNull(close);
        Assert.False(close.IsCompleted);
        context.Drain();

        Assert.True(close.IsCompletedSuccessfully);
        Assert.True(await close);
        Assert.Same(next, Assert.Single(source));

        void CloseOnAdd(object? sender, NotifyCollectionChangedEventArgs args)
        {
            if (args.Action == NotifyCollectionChangedAction.Add)
            {
                close = workspace!.RequestCloseAsync(document);
            }
        }
    }

    [Fact]
    public async Task RequestCloseAsync_OwnedSourceHandler_DefersRemoval()
    {
        using var context = new QueuedSynchronizationContext();
        using var workspace = new WorkspaceCollectionView<FakeDocument>();
        var document = new FakeDocument();
        var next = new FakeDocument();
        workspace.Add(document);
        var source = Assert.IsAssignableFrom<INotifyCollectionChanged>(workspace.Source);
        Task<bool>? close = null;
        source.CollectionChanged += (_, args) =>
        {
            if (args.Action == NotifyCollectionChangedAction.Add)
            {
                close = workspace.RequestCloseAsync(document);
            }
        };

        workspace.Add(next);
        Assert.NotNull(close);
        Assert.False(close.IsCompleted);
        context.Drain();

        Assert.True(close.IsCompletedSuccessfully);
        Assert.True(await close);
        Assert.Same(next, Assert.Single(workspace));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RequestCloseAsync_ApprovalDuringNotification_DefersRemoval(bool backingSource)
    {
        using var context = new QueuedSynchronizationContext();
        var decision = new TaskCompletionSource<bool>();
        var document = new FakeDocument { CloseReply = decision.Task };
        var next = new FakeDocument();
        var source = new ObservableCollection<FakeDocument>([document]);
        using var workspace = WorkspaceCollectionView<FakeDocument>.From(source);
        var close = workspace.RequestCloseAsync(document);
        Assert.Equal(1, document.Confirmations);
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
        Assert.False(close.IsCompleted);
        context.Drain();

        Assert.True(close.IsCompletedSuccessfully);
        Assert.True(await close);
        Assert.Same(next, Assert.Single(source));

        void ApproveOnAdd(object? sender, NotifyCollectionChangedEventArgs args)
        {
            if (args.Action == NotifyCollectionChangedAction.Add)
            {
                decision.SetResult(true);
            }
        }
    }
}
