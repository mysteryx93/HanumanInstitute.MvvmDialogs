namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Interface abstracting the interaction between view models and views when it comes to
/// opening dialogs using the MVVM pattern.
/// </summary>
public interface IDialogService
{
    /// <summary>
    /// Factory responsible for creating framework dialogs.
    /// </summary>
    IDialogManager DialogManager { get; }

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
    /// Displays a modal dialog of a type that is determined by the dialog type locator.
    /// </summary>
    /// <param name="ownerViewModel">A view model that represents the owner window of the dialog.</param>
    /// <param name="viewModel">The view model of the new dialog.</param>
    /// <returns>A nullable value of type <see cref="bool"/> that signifies how a window was closed by the user.</returns>
    /// <exception cref="InvalidOperationException">No view is registered with specified owner view model as data context.</exception>
    /// <exception cref="OperationCanceledException">The owner or the navigation host closed before the dialog.</exception>
    Task<bool?> ShowDialogAsync(INotifyPropertyChanged ownerViewModel, IModalDialogViewModel viewModel);

    /// <summary>
    /// Attempts to bring the window to the foreground and activates it.
    /// This method is not thread-safe and must be run on the UI thread.
    /// </summary>
    /// <param name="viewModel">The view model of the window.</param>
    /// <returns>True when the view came forward or its page animation started. False when no view is open
    /// or it cannot come forward now, such as a page that owns a modal or a request during a page animation.</returns>
    bool Activate(INotifyPropertyChanged viewModel);

    /// <summary>
    /// Closes a non-modal dialog that previously was opened using <see cref="Show"/>.
    /// This method is not thread-safe and must be run on the UI thread.
    /// </summary>
    /// <param name="viewModel">The view model of the dialog to close.</param>
    /// <returns>True if the view was found and the close request was issued.</returns>
    bool Close(INotifyPropertyChanged viewModel);

    /// <summary>
    /// Gets the page history of the navigation host that shows the owner, to bind Back or request it.
    /// Call on the UI thread once the owner is shown, such as from <see cref="IViewLoaded.OnLoaded"/>.
    /// </summary>
    /// <param name="ownerViewModel">A view model shown in the host.</param>
    /// <returns>The host's history, or null when the owner is not open in a navigation host, such as a desktop window.</returns>
    INavigationHistory? GetNavigation(INotifyPropertyChanged ownerViewModel);

    /// <summary>
    /// Creates a view model of specified type, using the ViewModelFactory passed in the constructor.
    /// </summary>
    /// <param name="type">The type of the view model to create.</param>
    /// <returns>The newly created view model.</returns>
    object CreateViewModel(Type type);

    /// <summary>
    /// Creates a view model of specified type, using the ViewModelFactory passed in the constructor.
    /// </summary>
    /// <typeparam name="T">The type of the view model to create.</typeparam>
    /// <returns>The newly created view model.</returns>
    T CreateViewModel<T>();
}
