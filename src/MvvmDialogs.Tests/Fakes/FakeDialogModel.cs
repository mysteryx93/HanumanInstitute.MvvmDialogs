namespace HanumanInstitute.MvvmDialogs.Tests;

public class FakeDialogModel : IModalDialogViewModel, ICloseable, IActivable, IViewLoaded, IViewClosed
{
    public event PropertyChangedEventHandler? PropertyChanged { add { } remove { } }
    public event EventHandler? RequestClose;
    public event EventHandler? RequestActivate;

    public bool? DialogResult { get; set; }
    public int Loads { get; private set; }
    public void OnLoaded() => Loads++;
    public virtual void OnClosed() { }

    public void Close() => RequestClose?.Invoke(this, EventArgs.Empty);
    public void Activate() => RequestActivate?.Invoke(this, EventArgs.Empty);
}
