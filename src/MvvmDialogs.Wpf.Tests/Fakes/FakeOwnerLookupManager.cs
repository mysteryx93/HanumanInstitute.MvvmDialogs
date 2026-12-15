namespace HanumanInstitute.MvvmDialogs.Wpf.Tests;

public class FakeOwnerLookupManager(IDialogFactory factory)
    : DialogManager(dialogFactory: factory, dispatcher: Dispatcher.CurrentDispatcher)
{
    public INotifyPropertyChanged OwnerModel { get; } = new FakeOwnerViewModel();
    public ViewWrapper OwnerView { get; } = new();
    public bool LookedForMainWindow { get; private set; }

    protected override bool IsDesignMode => false;

    public override IView? GetMainWindow()
    {
        LookedForMainWindow = true;
        return null;
    }

    public override IView? GetDummyWindow() => null;

    public override IView? FindViewByViewModel(INotifyPropertyChanged viewModel) =>
        ReferenceEquals(OwnerModel, viewModel) ? OwnerView : null;

    private class FakeOwnerViewModel : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged { add { } remove { } }
    }
}
