namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

public class ModalNavigationTests : NavigationTestBase
{
    [Fact]
    public void ShowDialogAsync_Second_AddToHistory()
    {
        var vm1 = new FirstViewModel();
        var vm2 = new SecondViewModel();

        DialogService.Show(null, vm1);
        _ = DialogService.ShowDialogAsync(vm1, vm2);

        Assert.Equal([vm1, vm2], NavigationManager.History);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [InlineData(null)]
    public async Task ShowDialogAsync_OnClose_ReturnsValueAndRestoresOwner(bool? dialogResult)
    {
        var vm1 = new FirstViewModel();
        var vm2 = new SecondViewModel
        {
            DialogResult = dialogResult
        };

        DialogService.Show(null, vm1);
        var task = DialogService.ShowDialogAsync(vm1, vm2);
        Assert.False(task.IsCompleted);
        vm2.OnRequestClose();
        var result = await task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.Equal(dialogResult, result);
        Assert.Same(vm1, NavigationManager.CurrentView?.DataContext);
    }

    [Fact]
    public async Task ShowDialogAsync_NestedDialogs_CompleteIndependently()
    {
        var vm1 = new FirstViewModel();
        var vm2 = new SecondViewModel();
        var vm3 = new ThirdViewModel();

        DialogService.Show(null, vm1);
        var t1 = DialogService.ShowDialogAsync(vm1, vm2);
        var t2 = DialogService.ShowDialogAsync(vm2, vm3);

        Assert.False(t1.IsCompleted);
        Assert.False(t2.IsCompleted);
        vm3.OnRequestClose();
        await t2.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.False(t1.IsCompleted);
        vm2.OnRequestClose();
        await t1.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Same(vm1, NavigationManager.CurrentView?.DataContext);
    }

    [Fact]
    public async Task ShowDialogAsync_LoadCallbackThrows_RestoresOwner()
    {
        var owner = new FirstViewModel();
        var modal = new LoadingModal();
        DialogService.Show(null, owner);
        var wrapper = new ViewNavigationWrapper(NavigationManager);
        wrapper.Initialize(modal, new(typeof(SecondView), () => new SecondView()));
        var ownerView = DialogManager.FindViewByViewModel(owner);

        var show = () => wrapper.ShowDialogAsync(ownerView);

        await Assert.ThrowsAsync<InvalidOperationException>(show);
        Assert.Same(owner, Assert.Single(NavigationManager.History));
        Assert.Same(owner, NavigationManager.CurrentViewModel);
    }

    private class LoadingModal : FirstViewModel, IModalDialogViewModel
    {
        public bool? DialogResult => true;
        public override void OnLoaded() => throw new InvalidOperationException("Load callback failed.");
    }

    [Fact]
    public async Task ShowDialogAsync_OwnerFirst_ShowFirstAfterClose()
    {
        var vm1 = new FirstViewModel();
        var vm2 = new SecondViewModel();
        var vm3 = new ThirdViewModel();

        DialogService.Show(null, vm1);
        DialogService.Show(null, vm2);
        var task = DialogService.ShowDialogAsync(vm1, vm3);
        vm3.OnRequestClose();
        await task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.Same(vm1, NavigationManager.CurrentView?.DataContext);
        Assert.Single(NavigationManager.History);
        Assert.Same(vm1, NavigationManager.History[0]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ShowDialogAsync_AlreadyOpenModel_RejectsDuplicate(bool alreadyModal)
    {
        var owner = new FirstViewModel();
        var editor = new SecondViewModel { DialogResult = true };
        DialogService.Show(null, owner);
        Task<bool?> firstDialog = null;
        if (alreadyModal)
        {
            firstDialog = DialogService.ShowDialogAsync(owner, editor);
        }
        else
        {
            DialogService.Show(owner, editor);
        }

        var show = () => DialogService.ShowDialogAsync(owner, editor)
            .WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidOperationException>(show);
        Assert.Equal([owner, editor], NavigationManager.History);
        if (firstDialog != null)
        {
            Assert.False(firstDialog.IsCompleted);
            editor.OnRequestClose();
            Assert.True(await firstDialog.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        }
    }

    [Fact]
    public void ShowDialogAsync_SynchronousContinuation_ShowsAgain()
    {
        var vm1 = new FirstViewModel();
        var vm2 = new SecondViewModel();
        Task second = null;

        DialogService.Show(null, vm1);
        var first = DialogService.ShowDialogAsync(vm1, vm2);
        first.ContinueWith(
            _ => second = DialogService.ShowDialogAsync(vm1, vm2),
            TaskContinuationOptions.ExecuteSynchronously);
        vm2.OnRequestClose();

        Assert.NotNull(second);
        Assert.False(second.IsCompleted);
        Assert.Same(vm2, NavigationManager.CurrentView?.DataContext);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ShowOrActivate_ModalOwner_LeavesModalInFront(bool activate)
    {
        var owner = new FirstViewModel();
        var modal = new SecondViewModel();
        DialogService.Show(null, owner);
        var pending = DialogService.ShowDialogAsync(owner, modal);

        if (activate)
        {
            NavigationManager.Activate(owner);
        }
        else
        {
            DialogService.Show(null, owner);
        }

        Assert.Same(modal, NavigationManager.CurrentViewModel);
        Assert.True(await NavigationManager.GoBackAsync());
        await pending.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Same(owner, Assert.Single(NavigationManager.History));
        Assert.Same(owner, NavigationManager.CurrentViewModel);
    }

    [Fact]
    public async Task Show_AboveModal_PreservesCoveredEditor()
    {
        var owner = new FirstViewModel();
        var modal = new SecondViewModel();
        var editor = new ThirdViewModel();
        DialogService.Show(null, owner);
        _ = DialogService.ShowDialogAsync(owner, modal);
        DialogService.Show(null, editor);

        DialogService.Show(null, new FirstViewModel());
        var wentBack = await NavigationManager.GoBackAsync();

        Assert.True(wentBack);
        Assert.Same(editor, NavigationManager.CurrentViewModel);
        Assert.Equal([owner, modal, editor], NavigationManager.History);
    }

    [Fact]
    public async Task GoBackAsync_OwnerReplacedBeforeLoad_StillNotifiesModel()
    {
        var owner = new FirstViewModel();
        var modal = new SecondViewModel();
        var observable = (INotifyPropertyChanged)NavigationManager;
        Task pending = null;
        observable.PropertyChanged += ShowModal;

        DialogService.Show(null, owner);

        Assert.Same(modal, NavigationManager.CurrentViewModel);
        Assert.True(await NavigationManager.GoBackAsync());
        await pending.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Same(owner, NavigationManager.CurrentViewModel);
        Assert.Equal(1, owner.LoadedCount);

        void ShowModal(object sender, PropertyChangedEventArgs e)
        {
            observable.PropertyChanged -= ShowModal;
            pending = DialogService.ShowDialogAsync(owner, modal);
            DialogService.Show(null, owner);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Close_OwnerOfNestedModals_CancelsOwnedDialogs(bool wrapOwner)
    {
        var owner = new FirstViewModel();
        var modal = new SecondViewModel();
        DialogService.Show(null, owner);
        var ownerView = wrapOwner
            ? NavigationManager.CurrentView.AsWrapper(NavigationManager)
            : DialogManager.FindViewByViewModel(owner);
        var dialog = new ViewNavigationWrapper(NavigationManager);
        dialog.Initialize(modal, new(typeof(SecondView), () => new SecondView()));
        var first = dialog.ShowDialogAsync(ownerView);
        var second = DialogService.ShowDialogAsync(modal, new ThirdViewModel());

        NavigationManager.Close(owner);

        Assert.True(first.IsCanceled);
        Assert.True(second.IsCanceled);
        Assert.Empty(NavigationManager.History);
        Assert.False(await NavigationManager.GoBackAsync());
    }

    [Fact]
    public async Task Close_IntermediatePageCallbackThrows_CompletesRemovedDialog()
    {
        var owner = new FirstViewModel();
        var middle = new ThrowingCloseViewModel();
        var modal = new SecondViewModel();
        var definition = new ViewDefinition(typeof(FirstView), () => new FirstView());
        NavigationManager.Show(owner, definition);
        NavigationManager.Show(middle, definition);
        var pending = NavigationManager.ShowDialogAsync(modal, definition, owner);

        var act = () => NavigationManager.Close(modal);

        Assert.Throws<InvalidOperationException>(act);
        Assert.True(pending.IsCompletedSuccessfully);
        Assert.Same(owner, Assert.Single(NavigationManager.History));
        await pending.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
    }
}
