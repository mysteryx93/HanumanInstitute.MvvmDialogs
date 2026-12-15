namespace HanumanInstitute.MvvmDialogs.Wpf.Tests;

public class FakeClosingManager : DialogManager
{
    public Task CloseAsync(IView window) => CloseBranchAsync(window);
}
