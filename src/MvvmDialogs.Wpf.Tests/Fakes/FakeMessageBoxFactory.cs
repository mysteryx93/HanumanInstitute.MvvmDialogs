namespace HanumanInstitute.MvvmDialogs.Wpf.Tests;

public class FakeMessageBoxFactory : DialogFactory
{
    public IView? Owner { get; private set; }

    public override object? ShowDialog<TSettings>(IView? owner, TSettings settings)
    {
        Owner = owner;
        return true;
    }

    public override Task<object?> ShowDialogAsync<TSettings>(IView? owner, TSettings settings)
    {
        Owner = owner;
        return Task.FromResult<object?>(true);
    }
}
