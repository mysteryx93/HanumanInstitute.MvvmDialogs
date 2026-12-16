namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

public class NavigationHistoryTests : NavigationTestBase
{
    [Fact]
    public void GetNavigation_OpenPage_ReturnsHistoryThatNotifiesCanGoBack()
    {
        var first = new FirstViewModel();
        DialogService.Show(null, first);
        var navigation = DialogService.GetNavigation(first)!;
        var changes = new List<string>();
        navigation.PropertyChanged += (_, e) => changes.Add(e.PropertyName);
        var couldGoBack = navigation.CanGoBack;

        DialogService.Show(first, new SecondViewModel());

        Assert.Same(NavigationManager, navigation);
        Assert.False(couldGoBack);
        Assert.True(navigation.CanGoBack);
        Assert.Contains(nameof(INavigationHistory.CanGoBack), changes);
        Assert.Contains(nameof(INavigationHistory.History), changes);
        Assert.Null(DialogService.GetNavigation(new ThirdViewModel()));
    }

    [Fact]
    public void CanGoBack_ValueUnchanged_DoesNotNotify()
    {
        var first = new FirstViewModel();
        DialogService.Show(null, first);
        var second = new SecondViewModel();
        DialogService.Show(first, second);
        var navigation = DialogService.GetNavigation(first)!;
        var changes = new List<string>();
        navigation.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        DialogService.Show(second, new ThirdViewModel());

        Assert.True(navigation.CanGoBack);
        Assert.Contains(nameof(INavigationHistory.History), changes);
        Assert.DoesNotContain(nameof(INavigationHistory.CanGoBack), changes);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(NavigationViewCacheMode.NoCache, false)]
    [InlineData(NavigationViewCacheMode.WeakCache, true)]
    [InlineData(NavigationViewCacheMode.StrongCache, true)]
    public async Task ShowAsync_BackRestoresModelWithViewDeclaredRetention(NavigationViewCacheMode? cache, bool reused)
    {
        var first = new FirstViewModel();
        var second = new SecondViewModel();
        await DialogService.ShowAsync(null, first, null, TestContext.Current.CancellationToken);
        var original = NavigationManager.CurrentView!;
        // Set after creation, as a style would. The page reads it when it becomes inactive.
        if (cache != null)
        {
            PageNavigation.SetViewCacheMode(original, cache);
        }
        await DialogService.ShowAsync(first, second, null, TestContext.Current.CancellationToken);
        Assert.True(await NavigationManager.GoBackAsync());
        Assert.Same(first, NavigationManager.CurrentViewModel);
        Assert.Equal(reused, ReferenceEquals(original, NavigationManager.CurrentView));
        Assert.Equal(1, first.LoadedCount);
        Assert.Equal(0, first.ClosedCount);
    }

    [Fact]
    public async Task ShowAsync_ReplaceRetiresLoginAfterPresentation()
    {
        var login = new FirstViewModel();
        var account = new SecondViewModel();
        DialogService.Show(null, login);
        await DialogService.ShowAsync(login, account, NavigationAction.Replace, TestContext.Current.CancellationToken);
        Assert.Same(account, Assert.Single(NavigationManager.History));
        Assert.Equal(1, login.ClosedCount);
        Assert.False(await NavigationManager.GoBackAsync());
    }

    [Fact]
    public async Task ShowAsync_ReplaceDoesNotAskSourceToClose()
    {
        var editor = new SecondViewModel { ClosingCancel = true };
        var next = new FirstViewModel();
        DialogService.Show(null, editor);

        await DialogService.ShowAsync(editor, next, NavigationAction.Replace, TestContext.Current.CancellationToken);

        Assert.Same(next, Assert.Single(NavigationManager.History));
        Assert.Equal(0, editor.ClosingRaised);
        Assert.Equal(1, editor.ClosedRaised);
    }

    [Fact]
    public async Task ShowAsync_OpenModel_MovesForwardWithLiveView()
    {
        var first = new FirstViewModel();
        var second = new SecondViewModel();
        await DialogService.ShowAsync(null, first, null, TestContext.Current.CancellationToken);
        var original = NavigationManager.CurrentView;
        await DialogService.ShowAsync(first, second, null, TestContext.Current.CancellationToken);

        await DialogService.ShowAsync(null, first, null, TestContext.Current.CancellationToken);

        Assert.Equal([second, first], NavigationManager.History);
        Assert.Same(original, NavigationManager.CurrentView);
    }

    [Theory]
    [InlineData(NavigationAction.Push)]
    [InlineData(NavigationAction.Replace)]
    public async Task ShowAsync_AbovePendingModal_KeepsResultPending(NavigationAction action)
    {
        var owner = new FirstViewModel();
        var modal = new SecondViewModel();
        var editor = new FirstViewModel();
        DialogService.Show(null, owner);
        var pending = DialogService.ShowDialogAsync(owner, modal);

        await DialogService.ShowAsync(null, editor, action, TestContext.Current.CancellationToken);

        Assert.Equal([owner, modal, editor], NavigationManager.History);
        Assert.False(pending.IsCompleted);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Show_OwnerNotCurrent_ShowsOnTop(bool asynchronous)
    {
        var first = new FirstViewModel();
        var second = new SecondViewModel();
        var third = new FirstViewModel();
        DialogService.Show(null, first);
        DialogService.Show(first, second);

        if (asynchronous)
        {
            await DialogService.ShowAsync(first, third, null, TestContext.Current.CancellationToken);
        }
        else
        {
            DialogService.Show(first, third);
        }

        Assert.Equal([first, second, third], NavigationManager.History);
    }

    [Fact]
    public async Task Show_PendingModalModel_OpensNewEntryAboveModal()
    {
        var owner = new FirstViewModel();
        var modal = new SecondViewModel();
        DialogService.Show(null, owner);
        var pending = DialogService.ShowDialogAsync(owner, modal);
        DialogService.Show(null, modal);

        var wentBack = await NavigationManager.GoBackAsync();

        Assert.True(wentBack);
        Assert.Equal([owner, modal], NavigationManager.History);
        Assert.Same(modal, NavigationManager.CurrentViewModel);
        Assert.False(pending.IsCompleted);
    }

    [Fact]
    public void Show_UnregisteredOwner_Throws()
    {
        var owner = new FirstViewModel();

        var act = () => DialogService.Show(owner, new SecondViewModel());

        Assert.Throws<InvalidOperationException>(act);
        Assert.Empty(NavigationManager.History);
    }

    [Fact]
    public void Show_ReplaceRetiresSource()
    {
        var login = new FirstViewModel();
        var account = new SecondViewModel();
        DialogService.Show(null, login);

        DialogService.Show(login, account, NavigationAction.Replace);

        Assert.Same(account, Assert.Single(NavigationManager.History));
        Assert.Equal(1, login.ClosedCount);
    }

    [Fact]
    public void Show_ManagerReplaceDefaultRetiresSource()
    {
        var login = new FirstViewModel();
        var account = new SecondViewModel();
        DialogManager.DefaultNavigationAction = NavigationAction.Replace;
        DialogService.Show(null, login);

        DialogService.Show(login, account);

        Assert.Same(account, Assert.Single(NavigationManager.History));
    }

    [Theory]
    [InlineData(NavigationViewCacheMode.WeakCache, null, true)]
    [InlineData(NavigationViewCacheMode.WeakCache, NavigationViewCacheMode.NoCache, false)]
    [InlineData(NavigationViewCacheMode.NoCache, null, false)]
    [InlineData(NavigationViewCacheMode.NoCache, NavigationViewCacheMode.WeakCache, true)]
    public async Task Show_ViewCacheModeOverridesManagerDefault(NavigationViewCacheMode managerDefault, NavigationViewCacheMode? cache, bool reused)
    {
        DialogManager.DefaultViewCacheMode = managerDefault;
        var first = new FirstViewModel();
        DialogService.Show(null, first);
        var original = NavigationManager.CurrentView!;
        if (cache != null)
        {
            PageNavigation.SetViewCacheMode(original, cache);
        }
        DialogService.Show(first, new SecondViewModel());

        var back = await NavigationManager.GoBackAsync();

        Assert.True(back);
        Assert.Same(first, NavigationManager.CurrentViewModel);
        Assert.Equal(reused, ReferenceEquals(original, NavigationManager.CurrentView));
    }

    [Fact]
    public async Task CanGoBack_ActionRegisteredOnRoot_NotifiesBinding()
    {
        var manager = NavigationManager;
        DialogService.Show(null, new FirstViewModel());
        var dismissed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var states = new List<bool>();
        manager.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(manager.CanGoBack))
            {
                states.Add(manager.CanGoBack);
            }
        };

        var dialog = manager.CancellableActions.RunAsync(() => dismissed.Task, () => dismissed.SetResult(true));

        try
        {
            Assert.Equal([true], states);
        }
        finally
        {
            dismissed.TrySetResult(true);
            await dialog;
        }
        Assert.Equal([true, false], states);
    }
}
