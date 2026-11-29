#if NET6_0_OR_GREATER
namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Tracks views and their event registrations by navigation root on the UI thread.
/// </summary>
internal class NavigationViewRegistry<TRoot> where TRoot : class
{
    private readonly List<Entry> _entries = [];

    /// <summary>
    /// Finds the most recently registered eligible view for the model.
    /// </summary>
    internal IView? FindView(INotifyPropertyChanged model, Predicate<IView> isOpen) =>
        _entries.FindLast(entry => ReferenceEquals(entry.View.ViewModel, model) && isOpen(entry.View))?.View;

    /// <summary>
    /// Finds the root associated with a registered view.
    /// </summary>
    internal TRoot? FindRoot(IView view) => _entries.Find(entry => ReferenceEquals(entry.View, view))?.Root;

    /// <summary>
    /// Reserves a view before subscribing to its events and releases that reservation on close or failure.
    /// </summary>
    /// <exception cref="InvalidOperationException">The view is already registered or its model belongs to another root.</exception>
    internal IDisposable Register(TRoot root, INotifyPropertyChanged model, IView view, Func<Action, IDisposable> subscribe)
    {
        if (_entries.Any(item => !ReferenceEquals(item.Root, root) && ReferenceEquals(item.View.ViewModel, model)))
        {
            throw new InvalidOperationException("The view model is already registered in another window.");
        }

        if (FindRoot(view) != null)
        {
            throw new InvalidOperationException("The view is already registered.");
        }

        var entry = new Entry(root, view);
        _entries.Add(entry);
        try
        {
            var registration = subscribe(Unregister);
            if (_entries.Contains(entry))
            {
                entry.Registration = registration;
            }
            else
            {
                registration.Dispose();
            }
            return registration;
        }
        catch
        {
            Unregister();
            throw;
        }

        void Unregister() => _entries.Remove(entry);
    }

    /// <summary>
    /// Removes the root's entries and attempts to dispose every associated registration.
    /// </summary>
    /// <exception cref="AggregateException">Disposing one or more registrations failed.</exception>
    internal void ReleaseRoot(TRoot root)
    {
        var entries = _entries.FindAll(entry => ReferenceEquals(entry.Root, root));
        _entries.RemoveAll(entry => ReferenceEquals(entry.Root, root));

        List<Exception>? errors = null;
        foreach (var item in entries)
        {
            try
            {
                item.Registration?.Dispose();
            }
            catch (Exception error)
            {
                (errors ??= []).Add(error);
            }
        }
        if (errors != null)
        {
            throw new AggregateException(errors);
        }
    }

    // Holds the root while the event registration is being acquired.
    private class Entry(TRoot root, IView view)
    {
        internal TRoot Root { get; } = root;
        internal IView View { get; } = view;
        internal IDisposable? Registration { get; set; }
    }
}
#endif
