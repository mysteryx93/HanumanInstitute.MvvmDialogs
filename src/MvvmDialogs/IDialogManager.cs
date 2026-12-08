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
    /// Gets or sets the defaults for Show and ShowAsync ShowOptions.
    /// </summary>
    ShowOptions DefaultShowOptions { get; }

    /// <summary>
    /// Shows a new window of specified type.
    /// </summary>
    /// <remarks>Off the UI thread, some platforms post presentation; failures then occur on the UI thread. Use ShowAsync to await presentation and observe its failures.</remarks>
    /// <param name="ownerViewModel">A view model that represents the owner window of the dialog.</param>
    /// <param name="viewModel">The view model of the new dialog.</param>
    /// <exception cref="InvalidOperationException">The owner is not registered, or another page change is awaiting its transition.</exception>
    /// <exception cref="OperationCanceledException">The navigation host has closed.</exception>
    void Show(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel);

    /// <summary>
    /// Shows a new window of specified type.
    /// </summary>
    /// <remarks>Off the UI thread, some platforms post presentation; failures then occur on the UI thread. Use ShowAsync to await presentation and observe its failures.</remarks>
    /// <param name="ownerViewModel">A view model that represents the owner window of the dialog.</param>
    /// <param name="viewModel">The view model of the new dialog.</param>
    /// <param name="options">Overrides the default navigation settings, or null to use them.</param>
    /// <exception cref="InvalidOperationException">The owner is not registered, or another page change is awaiting its transition.</exception>
    /// <exception cref="OperationCanceledException">The navigation host has closed.</exception>
    void Show(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel, ShowOptions? options);

    /// <summary>
    /// Shows a modeless view with the default navigation settings and waits until it is presented.
    /// </summary>
    /// <param name="ownerViewModel">The view model that requests the view, or null.</param>
    /// <param name="viewModel">The view model of the new view.</param>
    /// <exception cref="InvalidOperationException">The owner is not registered, or another page change is awaiting its transition.</exception>
    /// <exception cref="OperationCanceledException">The owner or the navigation host closed before the view was presented.</exception>
    Task ShowAsync(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel);

    /// <summary>
    /// Shows a modeless view and waits until it is presented.
    /// </summary>
    /// <param name="ownerViewModel">The view model that requests the view, or null.</param>
    /// <param name="viewModel">The view model of the new view.</param>
    /// <param name="options">Overrides the default navigation settings, or null to use them.</param>
    /// <exception cref="InvalidOperationException">The owner is not registered, or another page change is awaiting its transition.</exception>
    /// <exception cref="OperationCanceledException">The owner or the navigation host closed before the view was presented.</exception>
    Task ShowAsync(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel, ShowOptions? options);

    /// <summary>
    /// Shows a modeless view and waits until it is presented.
    /// </summary>
    /// <param name="ownerViewModel">The view model that requests the view, or null.</param>
    /// <param name="viewModel">The view model of the new view.</param>
    /// <param name="options">Overrides the default navigation settings, or null to use them.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="InvalidOperationException">The owner is not registered, or another page change is awaiting its transition.</exception>
    /// <exception cref="OperationCanceledException">The request was cancelled, or the owner or the navigation host closed before the view was presented.</exception>
    Task ShowAsync(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel, ShowOptions? options, CancellationToken cancellationToken);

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
    /// <param name="resultToString">A function to convert the result into a string for logging. If null, ToString will be used.</param>
    /// <typeparam name="TSettings">The settings type used to determine which dialog to show.</typeparam>
    /// <returns>The dialog result.</returns>
    Task<object?> ShowFrameworkDialogAsync<TSettings>(INotifyPropertyChanged? ownerViewModel, TSettings settings, Func<object?, string>? resultToString = null)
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
