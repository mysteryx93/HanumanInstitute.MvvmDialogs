#if NET6_0_OR_GREATER
namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Tracks views and their event registrations by navigation root on the UI thread.
/// </summary>
/// <typeparam name="TRoot">The navigation root type.</typeparam>
public class NavigationViewRegistry<TRoot> where TRoot : class
{
    private readonly List<Entry> _entries = [];

    /// <summary>
    /// Finds the most recently registered eligible view for the model instance.
    /// </summary>
    /// <param name="model">The ViewModel instance to find.</param>
    /// <param name="isOpen">Identifies views eligible for lookup.</param>
    /// <returns>The matching view, or null.</returns>
    public IView? FindView(INotifyPropertyChanged model, Predicate<IView> isOpen) =>
        _entries.FindLast(x => ReferenceEquals(x.View.ViewModel, model) && isOpen(x.View))?.View;

    /// <summary>
    /// Finds the root associated with a registered view.
    /// </summary>
    /// <param name="view">The registered view.</param>
    /// <returns>The associated root, or null.</returns>
    public TRoot? FindRoot(IView view) => _entries.Find(x => ReferenceEquals(x.View, view))?.Root;

    /// <summary>
    /// Reserves a view and subscribes to its events. Invoke the supplied unregister callback when the view closes.
    /// </summary>
    /// <param name="root">The navigation root that owns the view.</param>
    /// <param name="model">The ViewModel instance associated with the view.</param>
    /// <param name="view">The view to register.</param>
    /// <param name="subscribe">Subscribes to events and returns a disposable registration.</param>
    /// <returns>The registration returned by the subscription callback.</returns>
    /// <exception cref="InvalidOperationException">The view is registered or the model belongs to a different root.</exception>
    public IDisposable Register(TRoot root, INotifyPropertyChanged model, IView view, Func<Action, IDisposable> subscribe)
    {
        if (_entries.Any(x => !ReferenceEquals(x.Root, root) && ReferenceEquals(x.View.ViewModel, model)))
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
    /// Removes a root's entries and disposes their registrations.
    /// </summary>
    /// <param name="root">The root to release.</param>
    /// <exception cref="AggregateException">One or more registrations failed to dispose.</exception>
    public void ReleaseRoot(TRoot root)
    {
        var entries = _entries.FindAll(x => ReferenceEquals(x.Root, root));
        _entries.RemoveAll(x => ReferenceEquals(x.Root, root));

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
