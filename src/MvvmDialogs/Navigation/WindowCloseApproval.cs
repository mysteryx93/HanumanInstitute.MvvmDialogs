namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Keeps a navigation window open until its pages approve closure, then closes it without asking them again.
/// Both the window's closing event and a close request share one decision at a time.
/// A platform navigation extends it with how to ask its pages and how to close its window.
/// </summary>
public abstract class WindowCloseApproval
{
    // The decision under way, shared by the closing event and close requests.
    private Task<bool>? _pending;
    // Set while an approved close runs, so the window's closing event does not ask again.
    private bool _approved;

    /// <summary>
    /// Gets the logger that receives failures of a decision started by the closing event.
    /// </summary>
    protected virtual ILogger? Logger => null;

    /// <summary>
    /// Gets whether a decision is under way.
    /// </summary>
    public bool IsDeciding => _pending != null;

    /// <summary>
    /// Asks the pages to approve closing the window.
    /// </summary>
    /// <returns>True when every page approved.</returns>
    protected abstract Task<bool> ConfirmCloseAsync();

    /// <summary>
    /// Closes the window. Its closing event, if raised, lets the window close.
    /// </summary>
    protected abstract void CloseWindow();

    /// <summary>
    /// Gets whether the window can still close through this navigation. A detached navigation neither asks its pages nor closes the window.
    /// </summary>
    protected virtual bool CanClose => true;

    /// <summary>
    /// Handles the window's closing event. A decision that completes at once lets the event close the window or cancels it.
    /// Otherwise the event is canceled, and the window closes once the pages approve.
    /// </summary>
    /// <returns>True to cancel the platform's close.</returns>
    public bool OnClosing()
    {
        if (_approved || !CanClose)
        {
            return false;
        }
        if (_pending != null)
        {
            return true;
        }
        var decision = ConfirmCloseAsync();
        if (decision.Status == TaskStatus.RanToCompletion)
        {
            return !decision.Result;
        }
        ObserveAsync(Decide(decision));
        return true;
    }

    /// <summary>
    /// Asks the pages to approve closure, then closes the window. A decision already under way is shared.
    /// </summary>
    /// <returns>True when the window closed.</returns>
    public Task<bool> RequestCloseAsync()
    {
        if (_pending != null)
        {
            return _pending;
        }
        return CanClose ? Decide(ConfirmCloseAsync()) : Task.FromResult(false);
    }

    // Publishes the decision while it is under way.
    private Task<bool> Decide(Task<bool> decision)
    {
        var pending = CloseIfApprovedAsync(decision);
        _pending = pending.IsCompleted ? null : pending;
        return pending;
    }

    private async Task<bool> CloseIfApprovedAsync(Task<bool> decision)
    {
        try
        {
            if (!await decision.ConfigureAwait(true) || !CanClose)
            {
                return false;
            }
            _approved = true;
            try
            {
                CloseWindow();
            }
            finally
            {
                _approved = false;
            }
            return true;
        }
        finally
        {
            _pending = null;
        }
    }

    // The closing event has no caller to receive a failure.
    private async void ObserveAsync(Task<bool> decision)
    {
        try
        {
            await decision.ConfigureAwait(true);
        }
        catch (Exception error) when (Logger.LogHandlerFailure(error, "Window closing"))
        {
        }
    }
}
