namespace HanumanInstitute.MvvmDialogs.Wpf.Tests;

public class FakeSyncDialogFactory : DialogFactorySyncBase
{
    public FakeSyncDialogFactory() : base(null) { }

    public object? Result { get; set; }
    public IView? Owner { get; private set; }
    public object? Settings { get; private set; }

    public override object? ShowDialog<TSettings>(IView? owner, TSettings settings)
    {
        Owner = owner;
        Settings = settings;
        return Result;
    }
}
