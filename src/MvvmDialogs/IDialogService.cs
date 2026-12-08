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
    /// Displays a non-modal dialog of a type that is determined by the dialog type locator.
    /// </summary>
    /// <remarks>Off the UI thread, some platforms post presentation; failures then occur on the UI thread. Use ShowAsync to await presentation and observe its failures.</remarks>
    /// <param name="ownerViewModel">A view model that represents the owner window of the dialog.</param>
    /// <param name="viewModel">The view model of the new dialog.</param>
    /// <exception cref="InvalidOperationException">The owner is not registered, or another page change is awaiting its transition.</exception>
    /// <exception cref="OperationCanceledException">The navigation host has closed.</exception>
    void Show(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel);

    /// <summary>
    /// Displays a non-modal dialog of a type that is determined by the dialog type locator.
    /// Follows the same rules as ShowAsync, without a transition.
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
    /// <returns>true if a view was found and its activation method was called; otherwise, false.</returns>
    bool Activate(INotifyPropertyChanged viewModel);

    /// <summary>
    /// Closes a non-modal dialog that previously was opened using <see cref="Show(INotifyPropertyChanged?, INotifyPropertyChanged)"/>.
    /// This method is not thread-safe and must be run on the UI thread.
    /// </summary>
    /// <param name="viewModel">The view model of the dialog to close.</param>
    /// <returns>True if the view was found and the close request was issued.</returns>
    bool Close(INotifyPropertyChanged viewModel);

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
