namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Exposes the page history of one navigation host, such as a window or a single-view root.
/// Raises PropertyChanged for <see cref="History"/> when the history changes, and for <see cref="CanGoBack"/> when its value changes. Use it on the UI thread.
/// </summary>
public interface INavigationHistory : INotifyPropertyChanged
{
    /// <summary>
    /// Gets the models in navigation order as a live, read-only list.
    /// It raises CollectionChanged when the history changes, so a list control can bind to it.
    /// </summary>
    IReadOnlyList<INotifyPropertyChanged> History { get; }

    /// <summary>
    /// Gets whether Back can dismiss a popup or close the current page and reveal a previous one.
    /// </summary>
    bool CanGoBack { get; }

    /// <summary>
    /// Dismisses the newest popup, or closes the current page and reveals the previous one.
    /// The first page stays in place. Each closing model can veto through <see cref="IViewClosing"/>.
    /// </summary>
    /// <returns>True when a popup was dismissed or a page closed.</returns>
    Task<bool> GoBackAsync();

    /// <summary>
    /// Closes every page above the target, with one transition back to it.
    /// Each closing model can veto through <see cref="IViewClosing"/>, which leaves the history unchanged.
    /// </summary>
    /// <param name="target">A view model in this history.</param>
    /// <returns>True when pages closed and the target is current.</returns>
    Task<bool> GoBackAsync(INotifyPropertyChanged target);
}
