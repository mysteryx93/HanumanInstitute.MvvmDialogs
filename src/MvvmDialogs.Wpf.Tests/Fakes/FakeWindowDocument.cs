namespace HanumanInstitute.MvvmDialogs.Wpf.Tests;

public class FakeWindowDocument(string name, List<string> log) : FakeWindowOwner, IViewClosing, IViewClosed, IModalDialogViewModel
{
    public bool Approve { get; set; }

    public bool? DialogResult => Approve;

    public void OnClosing(CancelEventArgs e) => e.Cancel = true;

    public Task OnClosingAsync(CancelEventArgs e)
    {
        log.Add($"ask {name}");
        e.Cancel = !Approve;
        return Task.CompletedTask;
    }

    public void OnClosed() => log.Add($"close {name}");
}
