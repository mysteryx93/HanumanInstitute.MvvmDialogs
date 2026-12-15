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
    /// <param name="viewModelFactory">Function used to create view model instances. This function is used only by <see cref="IDialogService.CreateViewModel"/> and is not used internally.</param>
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
    /// This function is used only by <see cref="IDialogService.CreateViewModel"/> and is not used internally.
    /// </summary>
    protected Func<Type, object?>? ViewModelFactory { get; }

    /// <inheritdoc />
    public void Show(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel, NavigationAction? history = null) =>
        DialogManager.Show(ownerViewModel, viewModel, history);

    /// <inheritdoc />
    public Task ShowAsync(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel, NavigationAction? history = null) =>
        DialogManager.ShowAsync(ownerViewModel, viewModel, history, CancellationToken.None);

    /// <inheritdoc />
    public Task ShowAsync(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel, NavigationAction? history, CancellationToken cancellationToken) =>
        DialogManager.ShowAsync(ownerViewModel, viewModel, history, cancellationToken);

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
        if (window == null)
        {
            DialogManager.Logger?.ViewNotFound(viewModel.GetType());
            return false;
        }
        DialogManager.Logger?.ViewActivating(GetViewType(window), viewModel.GetType());
        if (window.Activate())
        {
            return true;
        }
        DialogManager.Logger?.ViewNotActivated(GetViewType(window), viewModel.GetType());
        return false;
    }

    /// <inheritdoc />
    public bool Close(INotifyPropertyChanged viewModel)
    {
        var window = DialogManager.FindViewByViewModel(viewModel);
        if (window == null)
        {
            DialogManager.Logger?.ViewNotFound(viewModel.GetType());
            return false;
        }
        DialogManager.Logger?.ViewClosing(GetViewType(window), viewModel.GetType());
        try
        {
            window.Close();
            return true;
        }
        catch (Exception error)
        {
            DialogManager.Logger?.CloseFailed(error, GetViewType(window), viewModel.GetType());
            return false;
        }
    }

    /// <inheritdoc />
    public INavigationHistory? GetNavigation(INotifyPropertyChanged ownerViewModel) => DialogManager.GetNavigation(ownerViewModel);

    /// <summary>
    /// Gets the view type for logging.
    /// A wrapper with a lazily created view can use its stored type.
    /// </summary>
    /// <param name="view">The view, or null.</param>
    /// <returns>The view type, or null when unknown.</returns>
    protected virtual Type? GetViewType(IView? view) => view?.RefObj?.GetType();

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">No view model factory is set, or it returned null.</exception>
    public object CreateViewModel(Type type) =>
        ViewModelFactory?.Invoke(type) ??
        throw new InvalidOperationException(
            $"ViewModelFactory was not set in the DialogService constructor or the function returned null for type '{type}'.");

    /// <inheritdoc />
    public T CreateViewModel<T>() => (T)CreateViewModel(typeof(T));
}
