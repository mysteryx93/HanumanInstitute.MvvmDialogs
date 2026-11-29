// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable SuspiciousTypeConversion.Global

using System.Diagnostics.CodeAnalysis;

namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Interface responsible for UI interactions.
/// </summary>
/// <typeparam name="T">The base data type of the dialog window for target framework.</typeparam>
public abstract class DialogManagerBase<T> : IDialogManager
{
    // Locator responsible for finding a dialog type matching a view model.
    protected IViewLocator ViewLocator { get; }

    // A factory to resolve framework dialog types.
    protected IDialogFactory DialogFactory { get; }

    /// <inheritdoc />
    public ILogger<IDialogManager>? Logger { get; }

    /// <inheritdoc />
    public bool AllowConcurrentDialogs { get; set; }

    // Returns whether the code is running in design mode.
    protected abstract bool IsDesignMode { get; }

    // Initializes a new instance of the DisplayManager class.
    // Locator responsible for finding a dialog type matching a view model.
    // A factory to resolve framework dialog types.
    // A ILogger to capture MvvmDialogs logs.
    protected DialogManagerBase(IViewLocator viewLocator, IDialogFactory dialogFactory, ILogger<DialogManagerBase<T>>? logger)
    {
        ViewLocator = viewLocator;
        DialogFactory = dialogFactory;
        DialogFactory.DialogManager = this;
        Logger = logger;
    }

    /// <inheritdoc />
    public virtual void Show(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel)
    {
        if (IsDesignMode)
        {
            return;
        }
        Dispatch(() =>
        {
            var viewDef = LocateView(viewModel, ownerViewModel);
            ShowResolvedView(ownerViewModel, viewModel, viewDef);
        });
    }

    // Resolves the mapped view and records the view model and owner for the presentation.
    internal ViewDefinition LocateView(INotifyPropertyChanged viewModel, INotifyPropertyChanged? ownerViewModel)
    {
        var viewDef = ViewLocator.Locate(viewModel);
        Logger?.LogInformation("View: {View}; ViewModel: {ViewModel}; Owner: {OwnerViewModel}", viewDef.ViewType, viewModel.GetType(), ownerViewModel?.GetType());
        return viewDef;
    }

    // Registers and shows a mapped view on the UI thread.
    internal virtual void ShowResolvedView(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel, ViewDefinition viewDef)
    {
        var owner = FindViewByViewModelOrThrow(ownerViewModel);
        var dialog = CreateDialog(viewModel, viewDef);
        var registration = RegisterView(viewModel, dialog, owner);
        try
        {
            dialog.Show(owner);
        }
        catch (Exception error)
        {
            ViewRegistration.Rollback(registration, error);
            throw;
        }
    }

    /// <inheritdoc />
    public virtual async Task ShowDialogAsync(INotifyPropertyChanged ownerViewModel, IModalDialogViewModel viewModel)
    {
        if (IsDesignMode)
        {
            return;
        }
        await await DispatchAsync(async () =>
        {
            var viewDef = LocateView(viewModel, ownerViewModel);

            var owner = FindViewByViewModelOrThrow(ownerViewModel);
            var dialog = CreateDialog(viewModel, viewDef);
            var registration = RegisterView(viewModel, dialog, owner);
            try
            {
                await PresentModalViewAsync(dialog, owner);
            }
            catch (Exception error)
            {
                ViewRegistration.Rollback(registration, error);
                throw;
            }

            Logger?.LogInformation("View: {View}; Result: {Result}", viewDef.ViewType, viewModel.DialogResult);
        });
    }

    // Resolves the view for a supplied view model.
    // The view model to look up.
    // The resolved view, or null when no view model is supplied.
    // No view exists for the supplied view model.
    [return: NotNullIfNotNull(nameof(viewModel))]
    protected IView? FindViewByViewModelOrThrow(INotifyPropertyChanged? viewModel) =>
        viewModel == null
            ? null
            : FindViewByViewModel(viewModel) ??
              throw new InvalidOperationException($"Cannot find View for viewModel of type {viewModel.GetType()}");

    // Creates and initializes the dialog from its mapped view definition.
    // The view model of the new dialog.
    // The view definition including its type and how to create one.
    // The initialized view.
    // Could not load view for view model.
    protected IView CreateDialog(INotifyPropertyChanged viewModel, ViewDefinition viewDef)
    {
        var dialog = viewDef.TypeDerivesFrom<IView>() ? (IView)viewDef.Create() :
            viewDef.TypeDerivesFrom<T>() ? CreateViewWrapper(viewModel, viewDef) :
            throw new TypeLoadException($"Only dialogs of type {typeof(T)} or {typeof(IView)} are supported.");
        dialog.Initialize(viewModel, viewDef);
        return dialog;
    }

    // Creates an uninitialized wrapper for a native view mapping.
    // The manager initializes the returned wrapper before registering it.
    // The view model of the View.
    // The view definition including its type and how to create one.
    protected abstract IView CreateViewWrapper(INotifyPropertyChanged viewModel, ViewDefinition viewDef);

    // Dispatches an action to the UI thread.
    // The action to execute on the UI thread.
    protected abstract void Dispatch(Action action);

    // Dispatches an asynchronous action to the UI thread.
    // The action to execute on the UI thread.
    // The return type of the dispatched function.
    protected abstract Task<D> DispatchAsync<D>(Func<D> action);

    // Awaits a modal view within its host's lifetime.
    protected virtual Task PresentModalViewAsync(IView view, IView owner) => view.ShowDialogAsync(owner);

    /// <inheritdoc />
    public virtual IDisposable RegisterView(INotifyPropertyChanged viewModel, IView dialog, IView? owner = null) =>
        SubscribeToViewEvents(viewModel, dialog, forwardLoadedAndClosed: true);

    // Attaches lifecycle handlers while allowing the platform to handle native closing
    // and unregister the view during cleanup.
    protected IDisposable SubscribeToViewEvents(
        INotifyPropertyChanged? viewModel,
        IView dialog,
        bool forwardLoadedAndClosed,
        EventHandler<CancelEventArgs>? closingHandler = null,
        Action? unregister = null)
    {
        if (closingHandler == null && viewModel is IViewClosing)
        {
            closingHandler = (_, e) => View_Closing(dialog, e);
        }

        return ViewRegistration.Attach(viewModel, dialog, Dispatch, forwardLoadedAndClosed, closingHandler, unregister);
    }

    // Wires model requests and cleanup for a page that handles its lifecycle callbacks.
    internal IDisposable SubscribeToNavigationEvents<TView>(INotifyPropertyChanged viewModel, NavigationPage<TView> page, Action? unregister = null)
        where TView : class =>
        ViewRegistration.Attach(viewModel, page, Dispatch, forwardLoadedAndClosed: false, closingHandler: null, unregister);

    private readonly CloseCoordinator _closeCoordinator = new();

    // Closes the managed descendants before closing the owner.
    // A veto or a change in ownership during confirmation stops the request.
    protected Task CloseBranchAsync(IView owner, CancelEventArgs? closing = null) =>
        _closeCoordinator.CloseAsync(owner, EnumerateCloseBranch(owner), closing);

    // Checks whether a view is already participating in a coordinated close.
    protected bool IsClosePending(IView view) => _closeCoordinator.IsPending(view);

    // Returns directly owned views in close order.
    // Return null for a view outside managed ownership.
    protected virtual IEnumerable<IView>? GetOwnedViews(IView owner) => null;

    // Enumerates current ownership edges, with each descendant before its owner.
    private IEnumerable<KeyValuePair<IView?, IView>> EnumerateCloseBranch(IView view, IView? owner = null)
    {
        var children = GetOwnedViews(view);
        if (children == null)
        {
            yield break;
        }
        foreach (var child in children)
        {
            foreach (var descendant in EnumerateCloseBranch(child, view))
            {
                yield return descendant;
            }
        }
        yield return new(owner, view);
    }

    /// <summary>
    /// Handles a native closing event and retries the close after asynchronous approval.
    /// </summary>
    /// <param name="dialog">The dialog being handled.</param>
    /// <param name="e">The event arguments.</param>
    public async void View_Closing(IView dialog, CancelEventArgs e)
    {
        if (e.Cancel)
        {
            return;
        }
        var decision = _closeCoordinator.ConfirmClosingAsync(dialog, e);
        var deferred = !decision.IsCompleted;
        if (deferred)
        {
            e.Cancel = true;
        }
        if (!await decision)
        {
            e.Cancel = true;
            return;
        }

        dialog.ClosingConfirmed = true;
        if (!deferred)
        {
            return;
        }

        try
        {
            dialog.Close();
        }
        finally
        {
            dialog.ClosingConfirmed = false;
        }
    }

    /// <summary>
    /// Evaluates the view model's close decision and rejects concurrent requests for that view.
    /// </summary>
    /// <param name="dialog">The dialog being handled.</param>
    public Task<bool> ConfirmViewClosingAsync(IView dialog) => _closeCoordinator.ConfirmClosingAsync(dialog, null);

    private readonly SemaphoreSlim _semaphoreShow = new(1);

    /// <inheritdoc />
    public virtual async Task<object?> ShowFrameworkDialogAsync<TSettings>(
        INotifyPropertyChanged? ownerViewModel,
        TSettings settings,
        Func<object?, string>? resultToString = null)
        where TSettings : DialogSettingsBase
    {
        if (IsDesignMode)
        {
            return null;
        }

        var serialize = !AllowConcurrentDialogs;
        Logger?.LogInformation("Dialog: {Dialog}; Title: {Title}", settings.GetType().Name, settings.Title);
        var result = await await DispatchAsync(() => PresentFrameworkDialogAsync(ownerViewModel, settings, serialize)).ConfigureAwait(true);
        Logger?.LogInformation("Dialog: {Dialog}; Result: {Result}", settings.GetType().Name, resultToString != null ? resultToString(result) : result?.ToString());
        return result;
    }

    // Presents a framework dialog on the UI thread. A multi-window host can bind the request
    // to its destination before awaiting that window's presentation queue.
    protected virtual async Task<object?> PresentFrameworkDialogAsync<TSettings>(INotifyPropertyChanged? ownerViewModel, TSettings settings, bool serialize)
        where TSettings : DialogSettingsBase
    {
        if (serialize)
        {
            await _semaphoreShow.WaitAsync();
        }
        IView? temporaryOwner = null;
        try
        {
            var owner = ownerViewModel == null
                ? null
                : FindViewByViewModel(ownerViewModel) ?? throw new ArgumentException($"No view found with specified ownerViewModel of type {ownerViewModel.GetType()}.");
            if (ownerViewModel == null && UseFallbackOwner(settings))
            {
                owner = GetMainWindow();
                if (owner?.IsVisible != true)
                {
                    owner = temporaryOwner = GetDummyWindow();
                }
            }
            return await DialogFactory.ShowDialogAsync(owner, settings).ConfigureAwait(true);
        }
        finally
        {
            try
            {
                temporaryOwner?.Close();
            }
            finally
            {
                if (serialize)
                {
                    _semaphoreShow.Release();
                }
            }
        }
    }

    // Determines whether a framework dialog with no requested owner should use a host window.
    internal virtual bool UseFallbackOwner(DialogSettingsBase settings) => true;

    /// <inheritdoc />
    public abstract IView? FindViewByViewModel(INotifyPropertyChanged viewModel);

    /// <inheritdoc />
    public abstract IView? GetMainWindow();

    /// <inheritdoc />
    public virtual IView? GetDummyWindow() => null;
}
