using System.Linq;
using HanumanInstitute.MvvmDialogs.FrameworkDialogs;
using Microsoft.UI.Xaml.Media;

namespace HanumanInstitute.MvvmDialogs.WinUI.Tests;

[Collection(nameof(WinUiCollection))]
[Trait("Category", "Integration")]
public class ContentDialogTests(WinUiSession session)
{
    private FakeDialogModel Root { get; } = new();
    private FakeConfirmingDialogModel Prompt { get; } = new();

    [Fact(Explicit = true)]
    public Task GoBackAsync_PopupVetoes_RemainsAvailableForRetry() => session.RunAsync(async () =>
    {
        var manager = await OpenWindowAsync();
        var navigation = Assert.Single(manager.Navigations);
        try
        {
            var result = new DialogService(manager).ShowDialogAsync(Root, Prompt);
            await WaitForOpenAsync(result);

            Assert.True(await navigation.GoBackAsync());

            // Back requests Hide. The native Closing deferral resumes on the dispatcher.
            await Task.Yield();
            Assert.Equal(1, Prompt.Confirmations);
            Assert.False(navigation.CurrentPage!.IsConfirming);
            Assert.False(result.IsCompleted);
            Assert.True(navigation.Popups.IsOpen);
            Assert.Same(Prompt, navigation.CurrentViewModel);
            Prompt.Approval = Task.FromResult(true);
            Assert.True(await navigation.GoBackAsync());
            Assert.Null(await result);
            Assert.Equal(2, Prompt.Confirmations);
            Assert.Equal(1, Prompt.Closes);
            Assert.False(navigation.Popups.IsOpen);
            Assert.False(navigation.CanGoBack);
            Assert.Same(Root, navigation.CurrentViewModel);
        }
        finally
        {
            navigation.Window!.Close();
        }
    });

    [Fact(Explicit = true)]
    public Task ShowDialogAsync_NestedPopup_RejectsImmediatelyAndReleasesSlotAfterClose() => session.RunAsync(async () =>
    {
        var manager = await OpenWindowAsync();
        var navigation = Assert.Single(manager.Navigations);
        var nested = new FakeConfirmingDialogModel { Approval = Task.FromResult(true) };
        try
        {
            var result = new DialogService(manager).ShowDialogAsync(Root, Prompt);
            await WaitForOpenAsync(result);
            Func<Task> show = () => manager.ShowDialogAsync(Prompt, nested);

            await Assert.ThrowsAsync<InvalidOperationException>(show);

            Assert.Null(manager.FindViewByViewModel(nested));
            Assert.Same(Prompt, navigation.CurrentViewModel);
            Prompt.Approval = Task.FromResult(true);
            Prompt.Close();
            await result;
            Assert.False(navigation.Popups.IsOpen);
            var retry = new DialogService(manager).ShowDialogAsync(Root, nested);
            await WaitForOpenAsync(retry);
            nested.Close();
            Assert.Null(await retry);
            Assert.Equal(1, nested.Closes);
        }
        finally
        {
            navigation.Window!.Close();
        }
    });

    [Fact(Explicit = true)]
    public Task ShowDialogAsync_WindowClosed_CancelsActiveAndQueuedPopups() => session.RunAsync(async () =>
    {
        var manager = await OpenWindowAsync();
        var navigation = Assert.Single(manager.Navigations);
        try
        {
            var active = new DialogService(manager).ShowDialogAsync(Root, Prompt);
            await WaitForOpenAsync(active);
            var next = new FakeConfirmingDialogModel();
            var queued = manager.ShowDialogAsync(Root, next);
            Assert.False(queued.IsCompleted);

            navigation.Window!.Close();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => active);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => queued);
            Assert.Empty(manager.Navigations);
            Assert.False(navigation.Popups.IsOpen);
            Assert.False(navigation.CancellableActions.Any);
            Assert.Equal(0, next.Loads);
        }
        finally
        {
            navigation.Window?.Close();
        }
    });

    [Fact(Explicit = true)]
    public Task ShowMessageBoxAsync_OwnerReshown_StaysOpenUntilBack() => session.RunAsync(async () =>
    {
        var manager = await OpenWindowAsync();
        var navigation = Assert.Single(manager.Navigations);
        try
        {
            await navigation.Ready;
            var result = new DialogService(manager).ShowMessageBoxAsync(Root, "Continue?");
            var root = navigation.CurrentView!.XamlRoot!;
            var dialog = await WaitForMessageBoxAsync(root);

            await manager.ShowAsync(null, Root, null, TestContext.Current.CancellationToken);

            Assert.Same(dialog, await WaitForMessageBoxAsync(root));
            Assert.False(result.IsCompleted);
            Assert.True(await navigation.GoBackAsync());
            Assert.Null(await result);
            Assert.False(navigation.Popups.IsOpen);
        }
        finally
        {
            navigation.Window!.Close();
        }
    });

    [Theory(Explicit = true)]
    [InlineData(MessageBoxButton.OkCancel, null, ContentDialogButton.Close, "OK", "", "Cancel")]
    [InlineData(MessageBoxButton.YesNo, false, ContentDialogButton.Secondary, "Yes", "No", "")]
    [InlineData(MessageBoxButton.YesNoCancel, true, ContentDialogButton.Primary, "Yes", "No", "Cancel")]
    public Task ShowMessageBoxAsync_OwnerlessPrompt_MapsNativeButtonsAndDismissesOnBack(
        MessageBoxButton buttons, bool? defaultValue, ContentDialogButton expected, string primary, string secondary, string cancel) =>
        session.RunAsync(async () =>
        {
            var manager = await OpenWindowAsync();
            var navigation = Assert.Single(manager.Navigations);
            try
            {
                await navigation.Ready;
                var settings = new MessageBoxSettings
                {
                    Title = "Editor",
                    Content = "Save changes?",
                    Button = buttons,
                    DefaultValue = defaultValue
                };
                var result = new DialogService(manager).ShowMessageBoxAsync(null, settings);

                var dialog = await WaitForMessageBoxAsync(navigation.CurrentView!.XamlRoot!);
                Assert.Equal("Editor", dialog.Title);
                Assert.Equal("Save changes?", dialog.Content);
                Assert.Equal(expected, dialog.DefaultButton);
                Assert.Equal(primary, dialog.PrimaryButtonText);
                Assert.Equal(secondary, dialog.SecondaryButtonText);
                Assert.Equal(cancel, dialog.CloseButtonText);
                Assert.True(await navigation.GoBackAsync());
                Assert.Null(await result);
                Assert.Same(Root, navigation.CurrentViewModel);
                Assert.False(navigation.CanGoBack);
            }
            finally
            {
                navigation.Window!.Close();
            }
        });

    private static async Task<ContentDialog> WaitForMessageBoxAsync(XamlRoot root)
    {
        var opened = new TaskCompletionSource<ContentDialog>(TaskCreationOptions.RunContinuationsAsynchronously);
        CompositionTarget.Rendering += CheckPopup;
        try
        {
            return await opened.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }
        finally
        {
            CompositionTarget.Rendering -= CheckPopup;
        }

        void CheckPopup(object? sender, object args)
        {
            var popups = VisualTreeHelper.GetOpenPopupsForXamlRoot(root);
            if (popups.Select(x => x.Child).OfType<ContentDialog>().FirstOrDefault() is { IsLoaded: true } dialog)
            {
                opened.TrySetResult(dialog);
            }
        }
    }

    private TaskCompletionSource _opened = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private async Task<DialogManager> OpenWindowAsync()
    {
        var locator = new StrongViewLocator();
        locator.Register<FakeDialogModel, Grid>();
        locator.Register<FakeConfirmingDialogModel, ContentDialog>(() =>
        {
            var dialog = new ContentDialog { Title = "Confirm", CloseButtonText = "Close" };
            dialog.Opened += (_, _) => _opened.TrySetResult();
            return dialog;
        });
        var manager = new DialogManager(locator);
        await manager.ShowAsync(null, Root);
        return manager;
    }

    private async Task WaitForOpenAsync(Task pending)
    {
        var opened = _opened.Task;
        await await Task.WhenAny(opened, pending);
        Assert.True(opened.IsCompletedSuccessfully);
        _opened = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
