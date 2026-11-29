namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// When implemented by a ViewModel, handles the View Closing event.
/// </summary>
public interface IViewClosing
{
    /// <summary>
    /// Called when the view is closing. If e.Cancel is set to true, <see cref="OnClosingAsync"/> will be called.
    /// </summary>
    /// <param name="e">The event arguments.</param>
    void OnClosing(CancelEventArgs e);

    /// <summary>
    /// Called when e.Cancel is set to true in <see cref="OnClosing"/>. Clear e.Cancel to approve
    /// the current close request. Other participants can still veto it.
    /// </summary>
    /// <param name="e">The event arguments.</param>
    Task OnClosingAsync(CancelEventArgs e);
}
