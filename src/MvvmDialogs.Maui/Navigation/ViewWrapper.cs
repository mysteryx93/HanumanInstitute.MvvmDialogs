namespace HanumanInstitute.MvvmDialogs.Maui.Navigation;

// Binds a MAUI view to its entry in a window's navigation stack.
internal class ViewWrapper(DialogManager manager) : NavigationPage<VisualElement>
{
    internal NavigationRoot Root { get; set; } = null!;

    protected override void Bind(VisualElement view, INotifyPropertyChanged model) => view.BindingContext = model;

    public override object RefObj => Realize();

    public override bool IsVisible => Ref is { } view && Root.IsCurrent(view);

    public override bool IsEnabled
    {
        get => Ref?.IsEnabled ?? true;
        set
        {
            if (Ref is { } view)
            {
                view.IsEnabled = value;
            }
        }
    }

    public override void Show(IView? owner) => Root.Present(this, null);
    public override Task ShowDialogAsync(IView owner) => Root.Present(this, owner);
    public override void Activate() => Root.Activate(this);
    protected override Task CloseAsync() => Root.CloseAsync(this);
    protected override Task<bool> ConfirmCloseAsync() => manager.ConfirmViewClosingAsync(this);
}
