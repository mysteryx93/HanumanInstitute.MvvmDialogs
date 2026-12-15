namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Provides a list of cancellable dialog actions such as message boxes or popups, useful for mobile back navigation.
/// Each navigation owns one, and Back dismisses its newest dialog before closing a page.
/// Create it on the UI thread: change notifications and posted dismissals run on that thread.
/// </summary>
public class CancellableActions
{
    private class Registration(Action cancel)
    {
        public Action Cancel { get; } = cancel;
        public bool Dismissing { get; set; }
    }

    private readonly List<Registration> _list = [];
    private readonly SynchronizationContext? _context = SynchronizationContext.Current;

    /// <summary>
    /// Occurs when a registration is added or removed, on the thread that created the list.
    /// </summary>
    public event EventHandler? Changed;

    private void NotifyChanged()
    {
        if (Changed == null)
        {
            return;
        }
        if (_context == null || SynchronizationContext.Current == _context)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            // A dispatcher can install a new context instance for each callback.
            _context.Post(_ => Changed?.Invoke(this, EventArgs.Empty), null);
        }
    }

    /// <summary>
    /// Registers cancel for back navigation while action runs,
    /// and removes the registration when the action completes or throws.
    /// </summary>
    /// <param name="action">The dialog operation to run.</param>
    /// <param name="cancel">The action that dismisses the dialog.</param>
    /// <typeparam name="T">The result type of the dialog operation.</typeparam>
    /// <returns>The result of the dialog operation.</returns>
    public async Task<T> RunAsync<T>(Func<Task<T>> action, Action cancel)
    {
        var entry = new Registration(cancel);
        lock (_list) { _list.Add(entry); }
        try
        {
            var pending = action();
            if (!pending.IsCompleted)
            {
                NotifyChanged();
            }
            return await pending.ConfigureAwait(true);
        }
        finally
        {
            lock (_list) { _list.Remove(entry); }
            NotifyChanged();
        }
    }

    /// <summary>
    /// Registers cancel for back navigation while action runs,
    /// and removes the registration when the action completes or throws.
    /// </summary>
    /// <param name="action">The dialog operation to run.</param>
    /// <param name="cancel">The action that dismisses the dialog.</param>
    /// <returns>A task that completes with the dialog operation.</returns>
    public Task RunAsync(Func<Task> action, Action cancel) =>
        RunAsync(async () =>
        {
            await action().ConfigureAwait(true);
            return true;
        }, cancel);

    /// <summary>
    /// Returns whether there are active dialog actions.
    /// </summary>
    public bool Any => Count != 0;

    /// <summary>
    /// Returns how many dialog actions are active.
    /// </summary>
    public int Count
    {
        get
        {
            lock (_list) { return _list.Count; }
        }
    }

    /// <summary>
    /// Attempts to dismiss the last registered dialog.
    /// </summary>
    /// <param name="post">Whether to dismiss after the current platform event returns, as Android Back requires.</param>
    /// <returns>True if a dismissal was requested or is already in progress.</returns>
    public bool CancelLast(bool post = false)
    {
        Registration? entry;
        lock (_list)
        {
            entry = _list.Count == 0 ? null : _list[_list.Count - 1];
            if (entry == null)
            {
                return false;
            }
            if (entry.Dismissing)
            {
                return true;
            }
            entry.Dismissing = true;
        }

        // Android needs dismissal to run after its platform Back event returns.
        if (post && _context != null)
        {
            _context.Post(_ => Dismiss(), null);
        }
        else
        {
            Dismiss();
        }
        return true;

        void Dismiss()
        {
            lock (_list)
            {
                if (!_list.Contains(entry))
                {
                    return;
                }
            }
            try
            {
                entry.Cancel();
            }
            finally
            {
                // A veto leaves the registration active for the next Back.
                lock (_list) { entry.Dismissing = false; }
            }
        }
    }
}
