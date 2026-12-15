namespace HanumanInstitute.MvvmDialogs.Wpf.Tests;

public class MessageBoxTests
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void ShowMessageBox_DesktopNotification_SkipsMainWindow(bool desktop, bool notification)
    {
        var factory = new FakeMessageBoxFactory
        {
            MessageBoxDefaultDesktopOnly = desktop,
            MessageBoxServiceNotification = notification
        };
        var manager = new FakeOwnerLookupManager(new FakeForwardingFactory(factory));

        var result = new DialogService(manager).ShowMessageBox(null, "Notification");

        Assert.True(result);
        Assert.Null(factory.Owner);
        Assert.False(manager.LookedForMainWindow);
    }

    [Fact]
    public void ShowMessageBox_ChainedFactory_PreservesOwnerOptionsAndNegativeAnswer()
    {
        var factory = new FakeSyncDialogFactory { Result = false };
        var manager = new FakeOwnerLookupManager(new FakeForwardingFactory(factory));
        var service = new DialogService(manager);

        var result = service.ShowMessageBox(manager.OwnerModel, "Save edits?", "Editor",
            FrameworkDialogs.MessageBoxButton.YesNoCancel, FrameworkDialogs.MessageBoxImage.Warning, null);

        Assert.False(result);
        Assert.Same(manager.OwnerView, factory.Owner);
        var settings = Assert.IsType<FrameworkDialogs.MessageBoxSettings>(factory.Settings);
        Assert.Equal("Save edits?", settings.Content);
        Assert.Equal("Editor", settings.Title);
        Assert.Equal(FrameworkDialogs.MessageBoxButton.YesNoCancel, settings.Button);
        Assert.Equal(FrameworkDialogs.MessageBoxImage.Warning, settings.Icon);
        Assert.Null(settings.DefaultValue);
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    public async Task ShowMessageBoxAsync_NoOwner_UsesFallbackForOrdinaryPrompts(
        bool defaultDesktopOnly, bool serviceNotification, bool usesFallback)
    {
        var factory = new FakeMessageBoxFactory
        {
            MessageBoxDefaultDesktopOnly = defaultDesktopOnly,
            MessageBoxServiceNotification = serviceNotification
        };
        var manager = new FakeOwnerLookupManager(new FakeForwardingFactory(factory));
        var service = new DialogService(manager);

        var result = await service.ShowMessageBoxAsync(null, "Notification");

        Assert.True(result);
        Assert.Null(factory.Owner);
        Assert.Equal(usesFallback, manager.LookedForMainWindow);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task ShowMessageBoxAsync_WithOwner_ForwardsOwnerEvenForDesktopNotifications(
        bool defaultDesktopOnly, bool serviceNotification)
    {
        var factory = new FakeMessageBoxFactory
        {
            MessageBoxDefaultDesktopOnly = defaultDesktopOnly,
            MessageBoxServiceNotification = serviceNotification
        };
        var manager = new FakeOwnerLookupManager(new FakeForwardingFactory(factory));
        var service = new DialogService(manager);

        await service.ShowMessageBoxAsync(manager.OwnerModel, "Owned prompt");

        Assert.Same(manager.OwnerView, factory.Owner);
    }
}
