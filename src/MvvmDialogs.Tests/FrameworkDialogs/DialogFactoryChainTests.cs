namespace HanumanInstitute.MvvmDialogs.Tests.FrameworkDialogs;

public class DialogFactoryChainTests
{
    [Fact]
    public void Constructor_CustomFactoryInChain_AllLinksShareTop()
    {
        var bottom = new ForwardingFactory(null);
        var middle = new ForwardingFactory(bottom);
        var top = new ForwardingFactory(middle);

        Assert.Same(top, middle.ChainTop);
        Assert.Same(top, bottom.ChainTop);
    }

    [Fact]
    public void GetDialogManager_TopReceivedManager_LowerLinkFindsIt()
    {
        var bottom = new ForwardingFactory(null);
        var top = new ForwardingFactory(bottom);
        var manager = new FakeDialogManager(top);

        Assert.Same(manager, bottom.GetDialogManager());
    }

    [Fact]
    public void GetDialogManager_NoManager_ThrowsInvalidOperation()
    {
        var factory = new ForwardingFactory(null);

        Assert.Throws<InvalidOperationException>(() => factory.GetDialogManager());
    }

    [Fact]
    public async Task ShowDialogAsync_LastLinkUnhandledSettings_ThrowsNotSupported()
    {
        var factory = new ForwardingFactory(null);

        await Assert.ThrowsAsync<NotSupportedException>(() => factory.ShowDialogAsync(null, new object()));
    }

    [Fact]
    public async Task ShowDialogAsync_UnhandledSettings_ReachesNextFactoryWithOriginalOwner()
    {
        var owner = new FakeView();
        var settings = new MessageBoxSettings();
        var next = new Mock<IDialogFactory>();
        next.Setup(x => x.ShowDialogAsync(owner, settings)).ReturnsAsync(true);
        var factory = new ForwardingFactory(next.Object);

        var result = await factory.ShowDialogAsync(owner, settings);

        Assert.Equal(true, result);
    }

    // Passes every request to the next factory.
    private class ForwardingFactory(IDialogFactory? chain) : DialogFactoryBase(chain);
}
