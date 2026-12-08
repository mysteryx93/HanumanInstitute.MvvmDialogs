namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Class abstracting the interaction between view models and views when it comes to
/// opening dialogs using the MVVM pattern.
/// </summary>
public abstract class DialogServiceBase : IDialogService
{
    /// <summary>
    /// Initializes a new instance of the DialogServiceBase class.
    /// </summary>
    /// <param name="dialogManager">Class responsible to manage UI interactions.</param>
    /// <param name="viewModelFactory">Function used to create view model instances. This function is used only by IDialogService.CreateViewModel and is not used internally.</param>
    protected DialogServiceBase(IDialogManager dialogManager, Func<Type, object?>? viewModelFactory)
    {
        DialogManager = dialogManager;
        ViewModelFactory = viewModelFactory;
    }

    /// <summary>
    /// Factory responsible for creating dialogs.
    /// </summary>
    public IDialogManager DialogManager { get; }

    /// <summary>
    /// Function used to create view model instances.
    /// This function is used only by IDialogService.CreateViewModel and is not used internally.
    /// </summary>
    protected Func<Type, object?>? ViewModelFactory { get; }

    /// <inheritdoc />
    public void Show(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel) =>
        Show(ownerViewModel, viewModel, null);

    /// <inheritdoc />
    public void Show(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel, ShowOptions? options) =>
        DialogManager.Show(ownerViewModel, viewModel, options);

    /// <inheritdoc />
    public Task ShowAsync(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel) =>
        ShowAsync(ownerViewModel, viewModel, null, CancellationToken.None);

    /// <inheritdoc />
    public Task ShowAsync(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel, ShowOptions? options) =>
        ShowAsync(ownerViewModel, viewModel, options, CancellationToken.None);

    /// <inheritdoc />
    public Task ShowAsync(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel, ShowOptions? options, CancellationToken cancellationToken) =>
        DialogManager.ShowAsync(ownerViewModel, viewModel, options, cancellationToken);

    /// <inheritdoc />
    public async Task<bool?> ShowDialogAsync(INotifyPropertyChanged ownerViewModel, IModalDialogViewModel viewModel)
    {
        await DialogManager.ShowDialogAsync(ownerViewModel, viewModel);
        return viewModel.DialogResult;
    }

    /// <inheritdoc />
    public bool Activate(INotifyPropertyChanged viewModel)
    {
        var window = DialogManager.FindViewByViewModel(viewModel);
        DialogManager.Logger?.LogInformation(
            "Activate View: {View}; ViewModel: {ViewModel}",
            GetViewType(window),
            viewModel.GetType());
        window?.Activate();
        return window != null;
    }

    /// <inheritdoc />
    public bool Close(INotifyPropertyChanged viewModel)
    {
        var window = DialogManager.FindViewByViewModel(viewModel);
        DialogManager.Logger?.LogInformation(
            "Close View: {View}; ViewModel: {ViewModel}",
            GetViewType(window),
            viewModel.GetType());
        if (window != null)
        {
            try
            {
                window.Close();
                return true;
            }
            catch (Exception e)
            {
                DialogManager.Logger?.LogWarning(e, "Failed to close dialog");
            }
        }
        return false;
    }

    /// <summary>
    /// Gets the view type for logging.
    /// A wrapper with a lazily created view can use its stored type.
    /// </summary>
    /// <param name="view">The view, or null.</param>
    /// <returns>The view type, or null when unknown.</returns>
    protected virtual Type? GetViewType(IView? view) => view?.RefObj?.GetType();

    /// <inheritdoc />
    public object CreateViewModel(Type type) =>
        ViewModelFactory?.Invoke(type) ??
        throw new NullReferenceException(
            $"ViewModelFactory was not set in the DialogService constructor or the function returned null for type '{type}'.");

    /// <inheritdoc />
    public T CreateViewModel<T>() => (T)CreateViewModel(typeof(T));
}
