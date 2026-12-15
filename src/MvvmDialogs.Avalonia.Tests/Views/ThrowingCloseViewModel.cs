namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests.Views;

public class ThrowingCloseViewModel : FirstViewModel
{
    public override void OnClosed() => throw new InvalidOperationException("Close callback failed.");
}
