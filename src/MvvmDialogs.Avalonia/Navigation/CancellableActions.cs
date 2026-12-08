namespace HanumanInstitute.MvvmDialogs.Avalonia.Navigation;

/// <summary>
/// Provides a list of cancellable dialog actions such as message boxes or popups, useful for mobile back navigation.
/// Each instance tracks its own registrations for navigation to dismiss.
/// Registrations can be scoped to an owner so Back dismisses a dialog in the requesting window.
/// </summary>
public class CancellableActions
{
    private sealed class Registration(Action cancel, object? scope)
    {
        public Action Cancel { get; } = cancel;
        public object? Scope { get; } = scope;
        public bool Dismissing { get; set; }
    }

    /// <summary>
    /// Gets the shared registry used by default navigation and overlay integrations.
    /// </summary>
    public static CancellableActions Default { get; } = new();

    private readonly List<Registration> _list = [];
    private event EventHandler? Changed;
    internal static readonly WeakEvent<CancellableActions, EventArgs> RegistrationsChanged = WeakEvent.Register<CancellableActions>(
        static (source, handler) => source.Changed += handler,
        static (source, handler) => source.Changed -= handler);

    private void NotifyChanged()
    {
        if (Changed == null)
        {
            return;
        }
        if (Dispatcher.UIThread.CheckAccess())
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            Dispatcher.UIThread.Post(NotifyChanged);
        }
    }

    /// <summary>
    /// Registers <paramref name="cancel"/> for back navigation while <paramref name="action"/> runs,
    /// and removes the registration when the action completes or throws.
    /// </summary>
    /// <param name="action">The dialog operation to run.</param>
    /// <param name="cancel">The action that dismisses the dialog.</param>
    /// <typeparam name="T">The result type of the dialog operation.</typeparam>
    /// <returns>The result of the dialog operation.</returns>
    public Task<T> RunAsync<T>(Func<Task<T>> action, Action cancel) => RunAsync(action, cancel, null);

    /// <summary>
    /// Registers <paramref name="cancel"/> for back navigation while <paramref name="action"/> runs,
    /// and removes the registration when the action completes or throws.
    /// </summary>
    /// <param name="action">The dialog operation to run.</param>
    /// <param name="cancel">The action that dismisses the dialog.</param>
    /// <param name="scope">The dialog owner, or null for an application-wide registration.</param>
    /// <typeparam name="T">The result type of the dialog operation.</typeparam>
    /// <returns>The result of the dialog operation.</returns>
    public async Task<T> RunAsync<T>(Func<Task<T>> action, Action cancel, object? scope)
    {
        var entry = new Registration(cancel, scope);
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
    /// <returns>True if a matching dismissal was requested or is already in progress.</returns>
    public bool CancelLast() => CancelLast(null);

    /// <summary>
    /// Attempts to dismiss the last dialog registered for this scope.
    /// </summary>
    /// <param name="scope">The owner or top-level view, or null to match any scope.</param>
    /// <returns>True if a matching dismissal was requested or is already in progress.</returns>
    public bool CancelLast(object? scope) => CancelLast(scope, post: false);

    internal bool CancelLast(object? scope, bool post)
    {
        Registration? entry;
        lock (_list)
        {
            entry = LastMatching(scope);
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
        if (post)
        {
            Dispatcher.UIThread.Post(Dismiss);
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

    internal bool CanCancel(object scope)
    {
        lock (_list) { return LastMatching(scope) != null; }
    }

    private Registration? LastMatching(object? scope) =>
        _list.FindLast(x => Matches(x.Scope, scope));

    private static bool Matches(object? owner, object? request)
    {
        if (owner == null || request == null || ReferenceEquals(owner, request))
        {
            return true;
        }
        if (owner is Visual visual && request is Visual source)
        {
            var top = TopLevel.GetTopLevel(visual);
            return top != null && ReferenceEquals(top, TopLevel.GetTopLevel(source));
        }
        return false;
    }
}
