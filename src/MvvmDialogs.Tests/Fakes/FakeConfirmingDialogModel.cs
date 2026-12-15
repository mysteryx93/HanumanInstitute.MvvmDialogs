namespace HanumanInstitute.MvvmDialogs.Tests;

public class FakeConfirmingDialogModel : FakeDialogModel, IViewClosing
{
    public Task<bool> Approval { get; set; } = Task.FromResult(false);
    public int Confirmations { get; private set; }
    public int Closes { get; private set; }

    public void OnClosing(CancelEventArgs e)
    {
        Confirmations++;
        e.Cancel = true;
    }

    public async Task OnClosingAsync(CancelEventArgs e) => e.Cancel = !await Approval;

    public override void OnClosed() => Closes++;
}
