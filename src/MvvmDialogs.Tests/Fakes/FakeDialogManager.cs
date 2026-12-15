namespace HanumanInstitute.MvvmDialogs.Tests;

// Supply only the platform operations. Registration, ownership and closing run in the real base class.
public class FakeDialogManager(IDialogFactory? factory = null)
    : DialogManagerBase<object>(new FakeViewLocator(), factory ?? Mock.Of<IDialogFactory>(), null)
{
    private class FakeViewLocator : StrongViewLocatorBase;

    public static string? FormatResult(object? result) => FormatDialogResult(result);

    public StrongViewLocatorBase Views => (StrongViewLocatorBase)ViewLocator;
    public IView? MainWindow { get; set; }
    public IView? DummyWindow { get; set; }
    public IView? RegisteredOwner { get; private set; }

    public override IView? GetMainWindow() => MainWindow;
    public override IView? GetDummyWindow() => DummyWindow;
    public override IView? FindViewByViewModel(INotifyPropertyChanged viewModel) =>
        ReferenceEquals(MainWindow?.ViewModel, viewModel) ? MainWindow : null;

    public override IDisposable RegisterView(INotifyPropertyChanged viewModel, IView dialog, IView? owner = null)
    {
        RegisteredOwner = owner;
        return base.RegisterView(viewModel, dialog, owner);
    }

    protected override bool IsDesignMode => false;
    protected override void Dispatch(Action action) => action();
    protected override IView CreateViewWrapper(INotifyPropertyChanged viewModel, ViewDefinition viewDef) =>
        throw new NotSupportedException("Register a custom IView for this model.");
}
