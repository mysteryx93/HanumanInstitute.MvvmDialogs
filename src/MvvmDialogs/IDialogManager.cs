namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Interface responsible for UI interactions.
/// </summary>
public interface IDialogManager
{
    /// <summary>
    /// Gets the ILogger that captures MvvmDialogs logs.
    /// </summary>
    ILogger<IDialogManager>? Logger { get; }

    /// <summary>
    /// Whether to allow multiple framework dialogs to be displayed at once.
    /// </summary>
    public bool AllowConcurrentDialogs { get; set; }

    /// <summary>
    /// Gets or sets how Show and ShowAsync change Back history when no history action is passed.
    /// </summary>
    NavigationAction DefaultNavigationAction { get; set; }

    /// <summary>
    /// Gets or sets how inactive pages keep their views when the view declares no cache mode.
    /// A page reads it when its view is created and when it becomes inactive.
    /// </summary>
    NavigationViewCacheMode DefaultViewCacheMode { get; set; }

    /// <summary>
    /// Runs a function on the manager's UI thread. Runs inline when already on that thread.
    /// </summary>
    /// <param name="action">The function to run.</param>
    /// <typeparam name="TResult">The function's result type.</typeparam>
    /// <returns>A task that completes when the function returns its result, including when the result is itself a task.</returns>
    Task<TResult> DispatchAsync<TResult>(Func<TResult> action);

    /// <summary>
    /// Evaluates the view model's close decision and rejects concurrent requests for that view.
    /// </summary>
    /// <param name="dialog">The dialog being handled.</param>
    /// <returns>True when the view may close.</returns>
    Task<bool> ConfirmViewClosingAsync(IView dialog);

    /// <summary>
    /// Gets the page history of the navigation host that shows the owner.
    /// Call on the UI thread.
    /// </summary>
    /// <param name="ownerViewModel">A view model shown in the host.</param>
    /// <returns>The host's history, or null when the owner is not open in a navigation host.</returns>
    INavigationHistory? GetNavigation(INotifyPropertyChanged ownerViewModel);

    /// <summary>
    /// Shows a modeless view. A navigation page plays the host's transition without waiting for it.
    /// A request made during another page change starts once that change finishes.
    /// </summary>
    /// <remarks>Background callers wait for UI setup and receive setup exceptions. Later transition failures surface on the UI thread.
    /// Use ShowAsync to await presentation and observe its failures.</remarks>
    /// <param name="ownerViewModel">The view model that requests the view, or null. A page navigates in its owner's window, or without an owner in the main window.</param>
    /// <param name="viewModel">The view model of the new view.</param>
    /// <param name="history">How the destination changes Back history in page navigation, or null for DialogManager.DefaultNavigationAction. NewWindow opens a new window instead.</param>
    /// <exception cref="InvalidOperationException">The owner is not registered.</exception>
    /// <exception cref="NotSupportedException">NewWindow was requested where the host can't open another window.</exception>
    /// <exception cref="OperationCanceledException">The navigation host has closed.</exception>
    void Show(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel, NavigationAction? history = null);

    /// <summary>
    /// Shows a modeless view and waits until it is presented.
    /// A request made during another page change starts once that change finishes.
    /// </summary>
    /// <param name="ownerViewModel">The view model that requests the view, or null. A page navigates in its owner's window, or without an owner in the main window.</param>
    /// <param name="viewModel">The view model of the new view.</param>
    /// <param name="history">How the destination changes Back history in page navigation, or null for DialogManager.DefaultNavigationAction. NewWindow opens a new window instead.</param>
    /// <exception cref="InvalidOperationException">The owner is not registered.</exception>
    /// <exception cref="NotSupportedException">NewWindow was requested where the host can't open another window.</exception>
    /// <exception cref="OperationCanceledException">The owner or the navigation host closed before the view was presented.</exception>
    Task ShowAsync(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel, NavigationAction? history = null);

    /// <summary>
    /// Shows a modeless view and waits until it is presented.
    /// A request made during another page change starts once that change finishes.
    /// </summary>
    /// <param name="ownerViewModel">The view model that requests the view, or null. A page navigates in its owner's window, or without an owner in the main window.</param>
    /// <param name="viewModel">The view model of the new view.</param>
    /// <param name="history">How the destination changes Back history in page navigation, or null for DialogManager.DefaultNavigationAction. NewWindow opens a new window instead.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="InvalidOperationException">The owner is not registered.</exception>
    /// <exception cref="NotSupportedException">NewWindow was requested where the host can't open another window.</exception>
    /// <exception cref="OperationCanceledException">The request was cancelled, or the owner or the navigation host closed before the view was presented.</exception>
    Task ShowAsync(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel, NavigationAction? history, CancellationToken cancellationToken);

    /// <summary>
    /// Shows a new dialog of specified type.
    /// </summary>
    /// <param name="ownerViewModel">A view model that represents the owner window of the dialog.</param>
    /// <param name="viewModel">The view model of the new dialog.</param>
    /// <returns>The dialog result.</returns>
    Task ShowDialogAsync(INotifyPropertyChanged ownerViewModel, IModalDialogViewModel viewModel);

    /// <summary>
    /// Shows a framework dialog whose type depends on the settings type.
    /// </summary>
    /// <param name="ownerViewModel">A view model that represents the owner window of the dialog.</param>
    /// <param name="settings">The settings to pass to the <see cref="IDialogFactory"/></param>
    /// <typeparam name="TSettings">The settings type used to determine which dialog to show.</typeparam>
    /// <returns>The dialog result.</returns>
    Task<object?> ShowFrameworkDialogAsync<TSettings>(INotifyPropertyChanged? ownerViewModel, TSettings settings)
        where TSettings : DialogSettingsBase;

    /// <summary>
    /// Returns the window with a DataContext equal to specified ViewModel.
    /// </summary>
    /// <param name="viewModel">The ViewModel to search for.</param>
    /// <returns>A IView, or null.</returns>
    IView? FindViewByViewModel(INotifyPropertyChanged viewModel);

    /// <summary>
    /// Returns the main window of the application.
    /// </summary>
    /// <returns>The main window.</returns>
    IView? GetMainWindow();

    /// <summary>
    /// Returns an empty window that can be used as an owner when none is specified.
    /// </summary>
    /// <returns>A temporary owner window, or null if the host does not provide one.</returns>
    IView? GetDummyWindow();

    /// <summary>
    /// Registers a view with its manager and subscribes to its lifecycle events.
    /// </summary>
    /// <param name="viewModel">The view model of the new dialog.</param>
    /// <param name="dialog">The dialog being shown.</param>
    /// <param name="owner">The owning view, or null to use the default host.</param>
    /// <returns>
    /// A handle that releases the registration. Dispose it if showing the dialog fails
    /// before <see cref="IView.Closed"/> is raised; otherwise leave it so close still unsubscribes.
    /// </returns>
    IDisposable RegisterView(INotifyPropertyChanged viewModel, IView dialog, IView? owner = null);
}
