namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

/// <summary>
/// Exercises navigation while application binding callbacks change the history.
/// </summary>
public class NavigationStackTests
{
    private readonly Surface _host = new();
    private NavigationStack<Page, object> Stack => _host.Stack;

    [Fact]
    public async Task Present_BindingClosesEarlierPage_ReplacesCorrectEntry()
    {
        var first = new Page(_host, new FirstViewModel());
        var second = new Page(_host, new SecondViewModel());
        var third = new Page(_host, new ThirdViewModel());
        await Stack.Present(first, null);
        await Stack.Present(second, null);
        await Stack.Present(third, null);
        var replacement = new Page(_host, second.ViewModel)
        {
            Binding = first.Close
        };

        await Stack.Present(replacement, null);

        Assert.Equal([third.ViewModel, replacement.ViewModel], Stack.History);
        Assert.Same(replacement, Stack.Current);
    }

    [Fact]
    public async Task Activate_BindingClosesTarget_LeavesItClosed()
    {
        var first = new Page(_host, new FirstViewModel());
        var second = new Page(_host, new SecondViewModel());
        await Stack.Present(first, null);
        await Stack.Present(second, null);
        first.Binding = first.Close;

        var activated = Stack.Activate(first.ViewModel);

        Assert.False(activated);
        Assert.Equal([second.ViewModel], Stack.History);
        Assert.Same(second.Ref, _host.CurrentView);
    }

    [Fact]
    public async Task RequestCloseAsync_VetoThenActivate_KeepsModelLoaded()
    {
        var model = new FirstViewModel();
        var page = new Page(_host, model)
        {
            CloseDecision = Task.FromResult(false)
        };
        await Stack.Present(page, null);
        await Stack.Present(new Page(_host, new SecondViewModel()), null);

        Assert.False(await Stack.RequestCloseAsync(page));
        Assert.True(Stack.Activate(model));
        Assert.Equal(1, model.LoadedCount);
        Assert.Equal(0, model.ClosedCount);
    }

    [Fact]
    public async Task Present_LoadedSubscriberReplacesPage_OnlyLoadsModelOnce()
    {
        var model = new FirstViewModel();
        var original = new Page(_host, model);
        var replacement = new Page(_host, model);
        original.Loaded += (_, _) => _ = Stack.Present(replacement, null);

        await Stack.Present(original, null);

        Assert.Same(replacement, Stack.Current);
        Assert.Equal(1, model.LoadedCount);
    }

    [Fact]
    public async Task GoBackAsync_BindingClosesPreviousPage_RevealsRemainingPage()
    {
        var first = new Page(_host, new FirstViewModel());
        var second = new Page(_host, new SecondViewModel());
        var third = new Page(_host, new ThirdViewModel());
        await Stack.Present(first, null);
        await Stack.Present(second, null);
        await Stack.Present(third, null);
        second.Binding = second.Close;

        var closed = await Stack.GoBackAsync();

        Assert.True(closed);
        Assert.Equal([first.ViewModel], Stack.History);
        Assert.Same(first.Ref, _host.CurrentView);
    }

    [Fact]
    public async Task GoBackAsync_PredecessorClosesDuringConfirmation_KeepsLastPage()
    {
        var approval = new TaskCompletionSource<bool>();
        var first = new Page(_host, new FirstViewModel());
        var second = new Page(_host, new SecondViewModel())
        {
            CloseDecision = approval.Task
        };
        await Stack.Present(first, null);
        await Stack.Present(second, null);

        var back = Stack.GoBackAsync();
        var wasPending = !back.IsCompleted;
        await Stack.RequestCloseAsync(first);
        approval.SetResult(true);

        Assert.True(wasPending);
        Assert.False(await back);
        Assert.False(Stack.CanPop);
        Assert.Same(second.ViewModel, Assert.Single(Stack.History));
    }

    [Fact]
    public async Task GoBackAsync_BindingClosesOnlyPredecessor_KeepsLastPage()
    {
        var first = new Page(_host, new FirstViewModel());
        var second = new Page(_host, new SecondViewModel());
        await Stack.Present(first, null);
        await Stack.Present(second, null);
        first.Binding = first.Close;

        var closed = await Stack.GoBackAsync();

        Assert.False(closed);
        Assert.Same(second.ViewModel, Assert.Single(Stack.History));
        Assert.Same(second.Ref, _host.CurrentView);
    }

    [Fact]
    public async Task GoBackAsync_BindingOpensModal_KeepsItsOwner()
    {
        var first = new Page(_host, new FirstViewModel());
        var second = new Page(_host, new SecondViewModel());
        var modal = new Page(_host, new ThirdViewModel());
        await Stack.Present(first, null);
        await Stack.Present(second, null);
        first.Binding = () => { _ = Stack.Present(modal, second); };

        var closed = await Stack.GoBackAsync();

        Assert.False(closed);
        Assert.Equal([first.ViewModel, second.ViewModel, modal.ViewModel], Stack.History);
        Assert.Same(second, modal.Owner);
        Assert.Same(modal.Ref, _host.CurrentView);
    }

    [Fact]
    public async Task Present_BindingClosesOwner_RejectsModal()
    {
        var owner = new Page(_host, new FirstViewModel());
        var modal = new Page(_host, new SecondViewModel())
        {
            Binding = owner.Close
        };
        await Stack.Present(owner, null);

        var present = () => { _ = Stack.Present(modal, owner); };

        Assert.Throws<InvalidOperationException>(present);
        Assert.Empty(Stack.History);
        Assert.Null(_host.CurrentView);
    }

    [Fact]
    public async Task Present_BindingReplacesOwner_UsesOpenOwner()
    {
        var owner = new Page(_host, new FirstViewModel());
        var replacement = new Page(_host, owner.ViewModel);
        var modal = new Page(_host, new SecondViewModel());
        await Stack.Present(owner, null);
        modal.Binding = () => { _ = Stack.Present(replacement, null); };

        var result = Stack.Present(modal, owner);

        Assert.False(result.IsCompleted);
        Assert.Same(replacement, modal.Owner);
        Assert.Same(modal.Ref, _host.CurrentView);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Present_LoadClosesAnotherPageThenFails_RestoresHistory(bool closeVisiblePage)
    {
        var first = new Page(_host, new FirstViewModel());
        var second = new Page(_host, new SecondViewModel());
        var third = new Page(_host, new ThirdViewModel());
        await Stack.Present(first, null);
        await Stack.Present(second, null);
        await Stack.Present(third, null);
        var replacement = new Page(_host, second.ViewModel);
        var pageToClose = closeVisiblePage ? third : first;
        var earlier = closeVisiblePage ? first : second;
        var visible = closeVisiblePage ? second : third;
        var failure = new InvalidOperationException("Loading the replacement failed.");
        replacement.Loaded += (_, _) =>
        {
            pageToClose.Close();
            throw failure;
        };

        var present = () => { _ = Stack.Present(replacement, null); };

        Assert.Same(failure, Assert.Throws<InvalidOperationException>(present));
        Assert.Equal([earlier.ViewModel, visible.ViewModel], Stack.History);
        Assert.Same(visible.Ref, _host.CurrentView);
        Assert.True(Stack.CanPop);
    }

    [Fact]
    public async Task Present_LoadOpensModalThenFails_CancelsModal()
    {
        var previous = new Page(_host, new FirstViewModel());
        var owner = new Page(_host, new SecondViewModel());
        var modal = new Page(_host, new ThirdViewModel());
        var failure = new InvalidOperationException("Loading the owner failed.");
        await Stack.Present(previous, null);
        Task modalResult = null;
        owner.Loaded += (_, _) =>
        {
            modalResult = Stack.Present(modal, owner);
            throw failure;
        };

        var present = () => { _ = Stack.Present(owner, null); };

        Assert.Same(failure, Assert.Throws<InvalidOperationException>(present));
        Assert.True(modalResult.IsCanceled);
        Assert.Equal([previous.ViewModel], Stack.History);
        Assert.Same(previous.Ref, _host.CurrentView);
    }

    [Fact]
    public async Task RequestCloseAsync_AsyncApproval_RaisesClosed()
    {
        var root = new Page(_host, new FirstViewModel());
        var model = new SecondViewModel
        {
            ClosingCancel = true,
            ClosingAsyncCancel = false
        };
        var child = new Page(_host, model);
        await Stack.Present(root, null);
        var dialog = Stack.Present(child, root);

        var closed = await Stack.RequestCloseAsync(child);

        Assert.True(closed);
        Assert.True(dialog.IsCompletedSuccessfully);
        Assert.Equal(1, model.ClosingRaised);
        Assert.Equal(1, model.ClosingAsyncRaised);
        Assert.Equal(1, model.ClosedRaised);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GoBackAsync_ModalReturnsPastEditor_HonorsConfirmation(bool approve)
    {
        var root = new Page(_host, new FirstViewModel());
        var editorModel = new SecondViewModel
        {
            ClosingCancel = true,
            ClosingAsyncCancel = !approve
        };
        var editor = new Page(_host, editorModel);
        var modal = new Page(_host, new ThirdViewModel());
        await Stack.Present(root, null);
        await Stack.Present(editor, null);
        var pending = Stack.Present(modal, root);

        var closed = await Stack.GoBackAsync();

        Assert.Equal(approve, closed);
        Assert.Equal(1, editorModel.ClosingAsyncRaised);
        Assert.Equal(approve ? 1 : 0, editorModel.ClosedRaised);
        Assert.Same(approve ? root : modal, Stack.Current);
        Assert.Equal(approve ? 1 : 3, Stack.History.Count);
        Assert.Equal(approve, pending.IsCompleted);
    }

    private class Surface : INavigationSurface<object>
    {
        public Surface() => Stack = new(this);

        public FakeDialogManager DialogManager { get; } = new(Mock.Of<IDialogFactory>());
        public NavigationStack<Page, object> Stack { get; }
        public object CurrentView { get; set; }
    }

    private class Page : NavigationPage<object>
    {
        private readonly Surface _host;

        public Page(Surface host, INotifyPropertyChanged model)
        {
            _host = host;
            Initialize(model, new(typeof(object), () => new object()));
        }

        public Action Binding { get; set; }
        public Task<bool> CloseDecision { get; set; }
        public override object RefObj => Ref;
        public override bool IsEnabled { get; set; } = true;
        public override bool IsVisible => Ref is { } view && ReferenceEquals(view, _host.CurrentView);

        protected override void Bind(object view, INotifyPropertyChanged model) => Binding?.Invoke();
        protected override Task<bool> ConfirmCloseAsync() => CloseDecision ?? _host.DialogManager.ConfirmViewClosingAsync(this);
        protected override Task CloseAsync() => _host.Stack.RequestCloseAsync(this);

        public override void Show(IView owner) => throw new NotSupportedException();
        public override Task ShowDialogAsync(IView owner) => throw new NotSupportedException();
        public override void Activate() => throw new NotSupportedException();
    }
}
