namespace HanumanInstitute.MvvmDialogs;

// Coordinates close confirmation and closes managed descendants before their owners.
internal class CloseCoordinator
{
    private readonly HashSet<IView> _confirming = [];
    private readonly HashSet<IView> _pending = [];

    // Indicates whether a view is already participating in a close request.
    public bool IsPending(IView view) => _pending.Contains(view);

    // Closes the branch one approved view at a time. If called during a host closing event,
    // a synchronously approved leaf can finish closing in that event.
    public async Task CloseAsync(IView owner, IEnumerable<KeyValuePair<IView?, IView>> liveBranch, CancelEventArgs? closing)
    {
        if (closing?.Cancel == true || owner.ClosingConfirmed)
        {
            return;
        }
        var branch = liveBranch.ToArray();
        if (branch.Length == 0)
        {
            return;
        }
        var views = branch.Select(entry => entry.Value);
        if (views.Any(IsPending))
        {
            if (closing != null)
            {
                closing.Cancel = true;
            }
            return;
        }

        _pending.UnionWith(views);
        try
        {
            var leafEvent = branch.Length == 1 ? closing : null;
            if (closing != null && leafEvent == null)
            {
                closing.Cancel = true;
                await Task.Yield();
            }
            for (var index = 0; index < branch.Length; index++)
            {
                if (!MatchesRemainingBranch(liveBranch, branch, index))
                {
                    return;
                }

                var view = branch[index].Value;
                var decision = ConfirmClosingAsync(view, leafEvent);
                var inOriginalEvent = leafEvent != null && decision.IsCompleted;
                if (leafEvent != null && !inOriginalEvent)
                {
                    leafEvent.Cancel = true;
                }
                if (!await decision || !MatchesRemainingBranch(liveBranch, branch, index))
                {
                    if (closing != null)
                    {
                        closing.Cancel = true;
                    }
                    return;
                }

                view.ClosingConfirmed = true;
                if (inOriginalEvent)
                {
                    return;
                }
                if (!TryCloseApprovedView(view))
                {
                    return;
                }
            }
        }
        finally
        {
            _pending.ExceptWith(views);
        }
    }

    // Checks the view model's close decision while rejecting concurrent confirmations for that view.
    public async Task<bool> ConfirmClosingAsync(IView view, CancelEventArgs? closingEvent)
    {
        if (view.ClosingConfirmed || view.ViewModel is not IViewClosing closing)
        {
            return true;
        }
        lock (_confirming)
        {
            if (!_confirming.Add(view))
            {
                return false;
            }
        }

        try
        {
            return await ConfirmModelClosingAsync(closing, closingEvent);
        }
        finally
        {
            lock (_confirming)
            {
                _confirming.Remove(view);
            }
        }
    }

    // Asks a model for its close decision, yielding before asynchronous confirmation.
    // The ViewModel that decides whether the view may close.
    // The native close request, if present.
    // True if the ViewModel approves the close request.
    internal static async Task<bool> ConfirmModelClosingAsync(IViewClosing closing, CancelEventArgs? closingEvent = null)
    {
        var args = closingEvent ?? new CancelEventArgs();
        // ReSharper disable once MethodHasAsyncOverload
        closing.OnClosing(args);
        if (args.Cancel)
        {
            // Let a native closing event return before asking for asynchronous confirmation.
            await Task.Yield();
            await closing.OnClosingAsync(args).ConfigureAwait(true);
        }
        return !args.Cancel;
    }

    // Observe whether the native close actually completed or another handler vetoed it.
    private static bool TryCloseApprovedView(IView view)
    {
        var closed = false;
        void OnClosed(object? sender, EventArgs e) => closed = true;

        try
        {
            view.Closed += OnClosed;
            view.Close();
            return closed;
        }
        finally
        {
            view.ClosingConfirmed = false;
            view.Closed -= OnClosed;
        }
    }

    // Compare the live ownership edges against the unclosed portion of the original branch.
    private static bool MatchesRemainingBranch(IEnumerable<KeyValuePair<IView?, IView>> liveBranch, KeyValuePair<IView?, IView>[] branch, int index)
    {
        foreach (var current in liveBranch)
        {
            if (index == branch.Length)
            {
                return false;
            }
            var expected = branch[index++];
            if (!ReferenceEquals(current.Key, expected.Key) || !ReferenceEquals(current.Value, expected.Value))
            {
                return false;
            }
        }
        return index == branch.Length;
    }
}
