#if NET6_0_OR_GREATER
namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// The navigation of one window, as the dialog manager uses it.
/// </summary>
/// <typeparam name="TPage">The platform page wrapper.</typeparam>
public interface INavigationManager<TPage> : INavigationHistory
    where TPage : class, IView
{
    /// <summary>
    /// Gets the dialog manager that supplies the defaults and close decisions of pages, or null.
    /// </summary>
    IDialogManager? DialogManager { get; }

    /// <summary>
    /// Gets a task that completes when the attached view is ready to present pages and dialogs.
    /// </summary>
    Task Ready { get; }

    /// <summary>
    /// Gets the presenter of dialogs in this window.
    /// </summary>
    NavigationDialogPresenter Dialogs { get; }

    /// <summary>
    /// Gets the page on top of the history, or null when no page is open.
    /// </summary>
    TPage? CurrentPage { get; }

    /// <summary>
    /// Checks whether a page is open in this navigation.
    /// </summary>
    /// <param name="page">The page to check.</param>
    /// <returns>True when the page is in the history.</returns>
    bool IsOpen(TPage page);

    /// <summary>
    /// Finds the open page of a view model.
    /// </summary>
    /// <param name="viewModel">The view model to find.</param>
    /// <returns>The page, or null when the view model has no open page.</returns>
    TPage? FindOpenView(INotifyPropertyChanged viewModel);

    /// <summary>
    /// Shows a page immediately without a transition.
    /// </summary>
    /// <param name="page">The page to show.</param>
    /// <param name="history">How the page changes Back history.</param>
    void Show(TPage page, NavigationAction history);

    /// <summary>
    /// Shows a page and completes when its transition is done.
    /// </summary>
    /// <param name="page">The page to show.</param>
    /// <param name="source">The view that requested the page, or null.</param>
    /// <param name="history">How the page changes Back history.</param>
    /// <param name="cancellationToken">Cancels the request before the handoff.</param>
    /// <returns>A task that completes when the page is on display.</returns>
    Task ShowAsync(TPage page, IView? source, NavigationAction history, CancellationToken cancellationToken);

    /// <summary>
    /// Shows a page as a modal of its owner and completes when it closes.
    /// </summary>
    /// <param name="page">The modal page.</param>
    /// <param name="owner">The page that owns the modal.</param>
    /// <returns>A task that completes when the modal closes.</returns>
    Task ShowDialogAsync(TPage page, IView owner);

    /// <summary>
    /// Brings an open page forward and activates its window.
    /// </summary>
    /// <param name="page">The page to activate.</param>
    /// <param name="history">How the page changes Back history.</param>
    /// <returns>False when the page isn't open or owns a modal.</returns>
    bool Activate(TPage page, NavigationAction history);

    /// <summary>
    /// Requests to close a page once it and the pages above it approve.
    /// </summary>
    /// <param name="page">The page to close.</param>
    /// <returns>A task that completes when the request is processed.</returns>
    Task CloseAsync(TPage page);

    /// <summary>
    /// Checks whether this navigation is displaying the page's view.
    /// </summary>
    /// <param name="page">The page to check.</param>
    /// <returns>True when the page's view is on display.</returns>
    bool IsCurrent(TPage page);

    /// <summary>
    /// Cancels this window's requests and closes its pages.
    /// </summary>
    void DetachView();

    /// <summary>
    /// Occurs when the attached window closes, after the navigation detaches. The dialog manager then releases the navigation.
    /// </summary>
    event EventHandler? WindowClosed;
}
#endif
