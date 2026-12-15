namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

public class FakeImmediateDispatcher : IDispatcher
{
    public bool CheckAccess() => true;

    public void VerifyAccess() { }

    public void Post(Action action, DispatcherPriority priority = default) => action();
}
