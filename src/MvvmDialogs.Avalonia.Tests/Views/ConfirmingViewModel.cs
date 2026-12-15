namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests.Views;

/// <summary>
/// A page view model that asks a callback to approve its closure.
/// </summary>
/// <param name="confirm">Returns whether the page may close.</param>
public class ConfirmingViewModel(Func<Task<bool>> confirm) : ReactiveObject, IViewClosing
{
    public void OnClosing(CancelEventArgs e) => e.Cancel = true;

    public async Task OnClosingAsync(CancelEventArgs e) => e.Cancel = !await confirm();
}
