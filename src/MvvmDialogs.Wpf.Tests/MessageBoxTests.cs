namespace HanumanInstitute.MvvmDialogs.Wpf.Tests;

/// <summary>
/// Checks how the dialog manager forwards message-box owners to the WPF factory.
/// </summary>
public class MessageBoxTests
{
    /// <summary>
    /// Desktop notifications bypass the fallback owner while explicit owners reach the factory.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task ShowMessageBoxAsync_UsesFallbackOnlyForOrdinaryOwnerlessCalls(
        bool defaultDesktopOnly,
        bool serviceNotification)
    {
        var factory = new RecordingFactory
        {
            MessageBoxDefaultDesktopOnly = defaultDesktopOnly,
            MessageBoxServiceNotification = serviceNotification
        };
        var manager = new RecordingManager(new ForwardingFactory(factory));
        var service = new DialogService(manager);

        await service.ShowMessageBoxAsync(null, "Notification");

        Assert.Equal(defaultDesktopOnly || serviceNotification ? 0 : 1, manager.FallbackRequests);
        Assert.Null(factory.Owner);

        await service.ShowMessageBoxAsync(new OwnerViewModel(), "Owned prompt");

        Assert.Same(manager.ExplicitOwner, factory.Owner);
    }

    private class RecordingFactory : DialogFactory
    {
        public ViewWrapper? Owner { get; private set; }

        public override Task<object?> ShowDialogAsync<TSettings>(ViewWrapper? owner, TSettings settings)
        {
            Owner = owner;
            return Task.FromResult<object?>(true);
        }
    }

    private class ForwardingFactory(IDialogFactory chain) : DialogFactoryBase(chain);

    private class RecordingManager(IDialogFactory factory)
        : DialogManager(dialogFactory: factory, dispatcher: Dispatcher.CurrentDispatcher)
    {
        public ViewWrapper ExplicitOwner { get; } = new();
        public int FallbackRequests { get; private set; }

        protected override bool IsDesignMode => false;

        public override IView? GetMainWindow()
        {
            FallbackRequests++;
            return null;
        }

        public override IView? GetDummyWindow() => null;

        public override IView? FindViewByViewModel(INotifyPropertyChanged viewModel) => ExplicitOwner;
    }

    private class OwnerViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged { add { } remove { } }
    }
}
