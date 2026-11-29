using Microsoft.UI.Xaml.Controls;

namespace HanumanInstitute.MvvmDialogs.WinUI.Navigation;

// Binds WinUI page content to its navigation entry.
internal class ViewWrapper(DialogManagerBase<FrameworkElement> manager) : NavigationPage<FrameworkElement>
{
    // Identifies the root selected from the caller's owner before presentation.
    internal NavigationRoot Root { get; set; } = null!;

    protected override void Bind(FrameworkElement view, INotifyPropertyChanged model) => view.DataContext = model;

    public override object RefObj => Realize();

    public override bool IsVisible => Root.IsCurrent(Ref);

    public override bool IsEnabled
    {
        get => Ref is not Control control || control.IsEnabled;
        set
        {
            if (Ref is Control control)
            {
                control.IsEnabled = value;
            }
        }
    }

    public override void Show(IView? owner) => Root.Present(this, null);

    public override Task ShowDialogAsync(IView owner) => Root.Present(this, owner);

    public override void Activate() => Root.Activate(this);

    protected override Task CloseAsync() => Root.CloseAsync(this);

    protected override Task<bool> ConfirmCloseAsync() => manager.ConfirmViewClosingAsync(this);
}
