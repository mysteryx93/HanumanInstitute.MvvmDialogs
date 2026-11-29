using HanumanInstitute.MvvmDialogs.Private;

namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Class abstracting the interaction between view models and views when it comes to
/// opening dialogs using the MVVM pattern in WPF.
/// </summary>
public abstract class DialogServiceBase : IDialogService
{
    // Initializes a new instance of the DialogServiceBase class.
    // Class responsible to manage UI interactions.
    // Function used to create view model instances. This function is used only by IDialogService.CreateViewModel and is not used internally.
    protected DialogServiceBase(IDialogManager dialogManager, Func<Type, object?>? viewModelFactory)
    {
        DialogManager = dialogManager;
        ViewModelFactory = viewModelFactory;
    }

    /// <summary>
    /// Factory responsible for creating dialogs.
    /// </summary>
    public IDialogManager DialogManager { get; }

    // Function used to create view model instances. This function is used only by IDialogService.CreateViewModel and is not used internally.
    protected Func<Type, object?>? ViewModelFactory { get; }

    /// <inheritdoc />
    public void Show(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel) =>
        ShowInternal(ownerViewModel, viewModel);

    /// <inheritdoc />
    public void Show<T>(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel) =>
        ShowInternal(ownerViewModel, viewModel);

    /// <inheritdoc />
    public Task<bool?> ShowDialogAsync(INotifyPropertyChanged ownerViewModel, IModalDialogViewModel viewModel) =>
        ShowDialogInternalAsync(ownerViewModel, viewModel);

    /// <inheritdoc />
    public Task<bool?> ShowDialogAsync<T>(INotifyPropertyChanged ownerViewModel, IModalDialogViewModel viewModel) =>
        ShowDialogInternalAsync(ownerViewModel, viewModel);

    /// <summary>
    /// Attempts to bring the window to the foreground and activates it.
    /// This method is not thread-safe and must be run on the UI thread.
    /// </summary>
    /// <param name="viewModel">The view model of the window.</param>
    /// <returns>true if a view was found and its activation method was called; otherwise, false.</returns>
    public bool Activate(INotifyPropertyChanged viewModel)
    {
        viewModel.CheckNotNull();

        var window = DialogManager.FindViewByViewModel(viewModel);
        DialogManager.Logger?.LogInformation(
            "Activate View: {View}; ViewModel: {ViewModel}",
            GetViewType(window),
            viewModel.GetType());
        window?.Activate();
        return window != null;
    }

    /// <summary>
    /// Closes a non-modal dialog that previously was opened using <see cref="DialogServiceBase.Show"/>.
    /// This method is not thread-safe and must be run on the UI thread.
    /// </summary>
    /// <param name="viewModel">The view model of the dialog to close.</param>
    /// <returns>True if the view was found and the close request was issued.</returns>
    public bool Close(INotifyPropertyChanged viewModel)
    {
        viewModel.CheckNotNull();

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

    // Gets the view type for logging. A wrapper with a lazily created view can use its stored type.
    protected virtual Type? GetViewType(IView? view) => view?.RefObj?.GetType();

    // Displays a non-modal dialog of specified type.
    // A view model that represents the owner window of the dialog.
    // The view model of the new dialog.
    // No view is registered with specified owner view model as data context.
    protected void ShowInternal(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel)
    {
        viewModel.CheckNotNull();

        DialogManager.Show(ownerViewModel, viewModel);
    }

    // Displays a modal dialog of specified type.
    // A view model that represents the owner window of the dialog.
    // The view model of the new dialog.
    // A nullable value of type bool that signifies how a window was closed by the user.
    // No view is registered with specified owner view model as data context.
    protected async Task<bool?> ShowDialogInternalAsync(INotifyPropertyChanged ownerViewModel, IModalDialogViewModel viewModel)
    {
        ownerViewModel.CheckNotNull();
        viewModel.CheckNotNull();

        await DialogManager.ShowDialogAsync(ownerViewModel, viewModel);
        return viewModel.DialogResult;
    }

    /// <inheritdoc />
    public object CreateViewModel(Type type) =>
        ViewModelFactory?.Invoke(type) ??
        throw new NullReferenceException(
            $"ViewModelFactory was not set in the DialogService constructor or the function returned null for type '{type}'.");

    /// <inheritdoc />
    public T CreateViewModel<T>() => (T)CreateViewModel(typeof(T));
}
