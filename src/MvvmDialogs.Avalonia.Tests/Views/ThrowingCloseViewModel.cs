namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests.Views;

internal class ThrowingCloseViewModel : FirstViewModel
{
    public override void OnClosed() => throw new InvalidOperationException("Close callback failed.");
}
