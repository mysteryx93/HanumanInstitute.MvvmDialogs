#if NET6_0_OR_GREATER
namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Tracks views and their event registrations by window navigation on the UI thread.
/// </summary>
/// <typeparam name="TNavigation">The navigation type, one per window.</typeparam>
public class NavigationViewRegistry<TNavigation> where TNavigation : class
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
    /// Finds the navigation associated with a registered view.
    /// </summary>
    /// <param name="view">The registered view.</param>
    /// <returns>The associated navigation, or null.</returns>
    public TNavigation? FindNavigation(IView view) => _entries.Find(x => ReferenceEquals(x.View, view))?.Navigation;

    /// <summary>
    /// Reserves a view and subscribes to its events. Invoke the supplied unregister callback when the view closes.
    /// </summary>
    /// <param name="navigation">The navigation that owns the view.</param>
    /// <param name="model">The ViewModel instance associated with the view.</param>
    /// <param name="view">The view to register.</param>
    /// <param name="subscribe">Subscribes to events and returns a disposable registration.</param>
    /// <returns>The registration returned by the subscription callback.</returns>
    /// <exception cref="InvalidOperationException">The view is registered or the model belongs to a different navigation.</exception>
    public IDisposable Register(TNavigation navigation, INotifyPropertyChanged model, IView view, Func<Action, IDisposable> subscribe)
    {
        if (_entries.Any(x => !ReferenceEquals(x.Navigation, navigation) && ReferenceEquals(x.View.ViewModel, model)))
        {
            throw new InvalidOperationException("The view model is already registered in another window.");
        }

        if (FindNavigation(view) != null)
        {
            throw new InvalidOperationException("The view is already registered.");
        }

        var entry = new Entry(navigation, view);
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
    /// Removes a navigation's entries and disposes their registrations.
    /// </summary>
    /// <param name="navigation">The navigation to release.</param>
    /// <exception cref="AggregateException">One or more registrations failed to dispose.</exception>
    public void ReleaseNavigation(TNavigation navigation)
    {
        var entries = _entries.FindAll(x => ReferenceEquals(x.Navigation, navigation));
        _entries.RemoveAll(x => ReferenceEquals(x.Navigation, navigation));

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

    // Holds the navigation while the event registration is being acquired.
    private class Entry(TNavigation navigation, IView view)
    {
        internal TNavigation Navigation { get; } = navigation;
        internal IView View { get; } = view;
        internal IDisposable? Registration { get; set; }
    }
}
#endif
