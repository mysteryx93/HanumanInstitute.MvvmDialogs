namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

// DialogManagerBase{T} with synchronous dispatch for unit tests.
internal sealed class FakeDialogManager : DialogManagerBase<object>
{
    public FakeDialogManager(IDialogFactory dialogFactory, IViewLocator viewLocator = null)
        : base(viewLocator ?? CreateDefaultLocator(), dialogFactory, null)
    {
    }

    public IView DummyWindow { get; set; }
    public IView MainWindow { get; set; }
    public IView CreatedDialog { get; set; }
    public IView OwnerView { get; set; }

    public IView RegisteredOwner { get; private set; }

    public override IDisposable RegisterView(INotifyPropertyChanged viewModel, IView dialog, IView owner = null)
    {
        RegisteredOwner = owner;
        return base.RegisterView(viewModel, dialog, owner);
    }

    protected override bool IsDesignMode => false;

    protected override IView CreateViewWrapper(INotifyPropertyChanged viewModel, ViewDefinition viewDef)
    {
        if (CreatedDialog == null)
        {
            throw new NotSupportedException();
        }

        return CreatedDialog;
    }

    protected override void Dispatch(Action action) => action();

    protected override Task<D> DispatchAsync<D>(Func<D> action) => Task.FromResult(action());

    public override IView FindViewByViewModel(INotifyPropertyChanged viewModel) => OwnerView;

    private static IViewLocator CreateDefaultLocator()
    {
        var locator = new Mock<IViewLocator>();
        locator
            .Setup(x => x.Locate(It.IsAny<INotifyPropertyChanged>()))
            .Returns(new ViewDefinition(typeof(object), () => new()));
        return locator.Object;
    }

    public override IView GetMainWindow() => MainWindow;

    public override IView GetDummyWindow() => DummyWindow;
}
