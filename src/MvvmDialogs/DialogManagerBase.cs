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
    /// <summary>
    /// Locator responsible for finding a dialog type matching a view model.
    /// </summary>
    protected IViewLocator ViewLocator { get; }

    /// <summary>
    /// A factory to resolve framework dialog types.
    /// </summary>
    protected IDialogFactory DialogFactory { get; }

    /// <inheritdoc />
    public ILogger<IDialogManager>? Logger { get; }

    /// <inheritdoc />
    public bool AllowConcurrentDialogs { get; set; }

    /// <inheritdoc />
    /// <remarks>
    /// Starts by keeping the current page in history and keeping inactive views.
    /// A platform with other defaults sets them in its constructor.
    /// </remarks>
    public ShowOptions DefaultShowOptions { get; } = new()
    {
        History = NavigationHistoryAction.Push,
        CacheView = NavigationCacheMode.WeakCache
    };

    /// <summary>
    /// Returns whether the code is running in design mode.
    /// </summary>
    protected abstract bool IsDesignMode { get; }

    /// <summary>
    /// Initializes a new instance of the DialogManagerBase class.
    /// </summary>
    /// <param name="viewLocator">Locator responsible for finding a dialog type matching a view model.</param>
    /// <param name="dialogFactory">A factory to resolve framework dialog types.</param>
    /// <param name="logger">An ILogger to capture MvvmDialogs logs.</param>
    protected DialogManagerBase(IViewLocator viewLocator, IDialogFactory dialogFactory, ILogger<DialogManagerBase<T>>? logger)
    {
        ViewLocator = viewLocator;
        DialogFactory = dialogFactory;
        DialogFactory.DialogManager = this;
        Logger = logger;
    }

    /// <inheritdoc />
    public void Show(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel) =>
        Show(ownerViewModel, viewModel, null);

    /// <inheritdoc />
    public virtual void Show(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel, ShowOptions? options)
    {
        if (IsDesignMode)
        {
            return;
        }
        var resolved = ResolveShowOptions(options);
        Dispatch(() =>
        {
            var owner = FindViewByViewModelOrThrow(ownerViewModel);
            ShowView(owner, viewModel, LocateView(viewModel, ownerViewModel), resolved);
        });
    }

    /// <inheritdoc />
    public Task ShowAsync(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel) =>
        ShowAsync(ownerViewModel, viewModel, null, CancellationToken.None);

    /// <inheritdoc />
    public Task ShowAsync(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel, ShowOptions? options) =>
        ShowAsync(ownerViewModel, viewModel, options, CancellationToken.None);

    /// <inheritdoc />
    public async Task ShowAsync(
        INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel,
        ShowOptions? options, CancellationToken cancellationToken)
    {
        if (IsDesignMode)
        {
            return;
        }
        var resolved = ResolveShowOptions(options);
        await await DispatchAsync(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            var owner = FindViewByViewModelOrThrow(ownerViewModel);
            return ShowViewAsync(owner, viewModel, LocateView(viewModel, ownerViewModel), resolved, cancellationToken);
        });
    }

    // Applies the call's overrides, then the manager's defaults.
    // Unset defaults push to history and use weak caching.
    private ShowOptions ResolveShowOptions(ShowOptions? request) => new()
    {
        History = request?.History ?? DefaultShowOptions.History ?? NavigationHistoryAction.Push,
        CacheView = request?.CacheView ?? DefaultShowOptions.CacheView ?? NavigationCacheMode.WeakCache
    };

    /// <summary>
    /// Shows a located modeless view on the UI thread, without a transition.
    /// A navigation page follows the same rules as ShowViewAsync.
    /// </summary>
    /// <param name="owner">The registered owner, or null.</param>
    /// <param name="viewModel">The view model to present.</param>
    /// <param name="definition">The located view.</param>
    /// <param name="options">The resolved options. Every property has a value.</param>
    protected virtual void ShowView(IView? owner, INotifyPropertyChanged viewModel, ViewDefinition definition, ShowOptions options)
    {
        var view = CreateDialog(viewModel, definition);
        var registration = RegisterView(viewModel, view, owner);
        try
        {
            if (view is INavigationPresentation page)
            {
                page.Show(options);
            }
            else
            {
                view.Show(owner);
            }
        }
        catch (Exception error)
        {
            RollbackFailedShow(view, viewModel, registration, error);
            throw;
        }
    }

    /// <summary>
    /// Shows a located modeless view on the UI thread. A navigation page awaits its host's transition.
    /// </summary>
    /// <param name="owner">The registered owner, or null.</param>
    /// <param name="viewModel">The view model to present.</param>
    /// <param name="definition">The located view.</param>
    /// <param name="options">The resolved options. Every property has a value.</param>
    /// <param name="token">Cancels the request.</param>
    /// <exception cref="InvalidOperationException">Another page change is awaiting its transition.</exception>
    protected virtual async Task ShowViewAsync(
        IView? owner, INotifyPropertyChanged viewModel,
        ViewDefinition definition, ShowOptions options, CancellationToken token)
    {
        var view = CreateDialog(viewModel, definition);
        var registration = RegisterView(viewModel, view, owner);
        try
        {
            if (view is INavigationPresentation page)
            {
                await page.ShowAsync(owner, options, token);
            }
            else
            {
                view.Show(owner);
            }
        }
        catch (Exception error)
        {
            RollbackFailedShow(view, viewModel, registration, error);
            throw;
        }
    }

    // Keep the registration if the destination became current before the failure.
    private void RollbackFailedShow(IView view, INotifyPropertyChanged viewModel, IDisposable registration, Exception error)
    {
        if (view is not INavigationPresentation || !ReferenceEquals(FindViewByViewModel(viewModel), view))
        {
            ViewRegistration.Rollback(registration, error);
        }
    }

    /// <summary>
    /// Releases a view registration after its presentation fails.
    /// </summary>
    /// <param name="registration">The registration to release.</param>
    /// <param name="error">The presentation error.</param>
    protected void RollbackViewRegistration(IDisposable registration, Exception error) => ViewRegistration.Rollback(registration, error);

    /// <summary>
    /// Resolves the view for a ViewModel and logs its owner.
    /// </summary>
    /// <param name="viewModel">The ViewModel whose view is located.</param>
    /// <param name="ownerViewModel">The owner used for logging, or null.</param>
    /// <returns>The located view definition.</returns>
    public ViewDefinition LocateView(INotifyPropertyChanged viewModel, INotifyPropertyChanged? ownerViewModel)
    {
        var viewDef = ViewLocator.Locate(viewModel);
        Logger?.LogInformation("View: {View}; ViewModel: {ViewModel}; Owner: {OwnerViewModel}", viewDef.ViewType, viewModel.GetType(), ownerViewModel?.GetType());
        return viewDef;
    }

    /// <summary>
    /// Registers and shows a resolved view on the UI thread.
    /// </summary>
    /// <param name="ownerViewModel">The owner of the view, or null.</param>
    /// <param name="viewModel">The ViewModel to show.</param>
    /// <param name="viewDef">The resolved view definition.</param>
    protected virtual void ShowResolvedView(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel, ViewDefinition viewDef)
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

    /// <summary>
    /// Resolves the view for a supplied view model.
    /// </summary>
    /// <param name="viewModel">The view model to look up.</param>
    /// <returns>The resolved view, or null when no view model is supplied.</returns>
    /// <exception cref="InvalidOperationException">No view exists for the supplied view model.</exception>
    [return: NotNullIfNotNull(nameof(viewModel))]
    protected IView? FindViewByViewModelOrThrow(INotifyPropertyChanged? viewModel) =>
        viewModel == null
            ? null
            : FindViewByViewModel(viewModel) ??
              throw new InvalidOperationException($"Cannot find View for viewModel of type {viewModel.GetType()}");

    /// <summary>
    /// Creates and initializes the dialog from its mapped view definition.
    /// </summary>
    /// <param name="viewModel">The view model of the new dialog.</param>
    /// <param name="viewDef">The view definition including its type and how to create one.</param>
    /// <returns>The initialized view.</returns>
    /// <exception cref="TypeLoadException">Could not load view for view model.</exception>
    protected IView CreateDialog(INotifyPropertyChanged viewModel, ViewDefinition viewDef)
    {
        var dialog = viewDef.TypeDerivesFrom<IView>() ? (IView)viewDef.Create() :
            viewDef.TypeDerivesFrom<T>() ? CreateViewWrapper(viewModel, viewDef) :
            throw new TypeLoadException($"Only dialogs of type {typeof(T)} or {typeof(IView)} are supported.");
        dialog.Initialize(viewModel, viewDef);
        return dialog;
    }

    /// <summary>
    /// Creates an uninitialized wrapper for a native view mapping.
    /// The manager initializes the returned wrapper before registering it.
    /// </summary>
    /// <param name="viewModel">The view model of the View.</param>
    /// <param name="viewDef">The view definition including its type and how to create one.</param>
    /// <returns>The uninitialized wrapper.</returns>
    protected abstract IView CreateViewWrapper(INotifyPropertyChanged viewModel, ViewDefinition viewDef);

    /// <summary>
    /// Dispatches an action to the UI thread.
    /// </summary>
    /// <param name="action">The action to execute on the UI thread.</param>
    protected abstract void Dispatch(Action action);

    /// <summary>
    /// Dispatches an asynchronous action to the UI thread.
    /// </summary>
    /// <param name="action">The action to execute on the UI thread.</param>
    /// <typeparam name="D">The return type of the dispatched function.</typeparam>
    /// <returns>The result of the function.</returns>
    protected abstract Task<D> DispatchAsync<D>(Func<D> action);

    /// <summary>
    /// Awaits a modal view within its host's lifetime.
    /// </summary>
    /// <param name="view">The modal view.</param>
    /// <param name="owner">The owner of the modal view.</param>
    protected virtual Task PresentModalViewAsync(IView view, IView owner) => view.ShowDialogAsync(owner);

    /// <inheritdoc />
    public virtual IDisposable RegisterView(INotifyPropertyChanged viewModel, IView dialog, IView? owner = null) =>
        SubscribeToViewEvents(viewModel, dialog, forwardLoadedAndClosed: true);

    /// <summary>
    /// Attaches lifecycle handlers while allowing the platform to handle native closing
    /// and unregister the view during cleanup.
    /// </summary>
    /// <param name="viewModel">The view model of the view, or null.</param>
    /// <param name="dialog">The view to attach.</param>
    /// <param name="forwardLoadedAndClosed">Whether the view's Loaded and Closed events notify the view model.</param>
    /// <param name="closingHandler">Handles the view's Closing event, or null to ask an IViewClosing view model.</param>
    /// <param name="unregister">Releases the platform's tracking of the view when it closes, or null.</param>
    /// <returns>The registration that detaches the handlers.</returns>
    protected IDisposable SubscribeToViewEvents(
        INotifyPropertyChanged? viewModel, IView dialog, bool forwardLoadedAndClosed,
        EventHandler<CancelEventArgs>? closingHandler = null, Action? unregister = null)
    {
        if (closingHandler == null && viewModel is IViewClosing)
        {
            closingHandler = (_, e) => View_Closing(dialog, e);
        }

        return ViewRegistration.Attach(viewModel, dialog, Dispatch, forwardLoadedAndClosed, closingHandler, unregister);
    }

    /// <summary>
    /// Wires model requests and cleanup for a page that handles its lifecycle callbacks.
    /// </summary>
    /// <param name="viewModel">The page's view model.</param>
    /// <param name="page">The navigation page.</param>
    /// <param name="unregister">Releases platform tracking when the page closes.</param>
    /// <returns>The registration that detaches the handlers.</returns>
    protected IDisposable SubscribeToNavigationEvents<TView>(INotifyPropertyChanged viewModel, NavigationPage<TView> page, Action? unregister = null)
        where TView : class =>
        ViewRegistration.Attach(viewModel, page, Dispatch, forwardLoadedAndClosed: false, closingHandler: null, unregister);

    private readonly CloseCoordinator _closeCoordinator = new();

    /// <summary>
    /// Closes the managed descendants before closing the owner.
    /// A veto or a change in ownership during confirmation stops the request.
    /// </summary>
    /// <param name="owner">The view to close with its descendants.</param>
    /// <param name="closing">The native closing request to cancel while confirmation runs, or null.</param>
    protected Task CloseBranchAsync(IView owner, CancelEventArgs? closing = null) =>
        _closeCoordinator.CloseAsync(owner, EnumerateCloseBranch(owner), closing);

    /// <summary>
    /// Checks whether a view is already participating in a coordinated close.
    /// </summary>
    /// <param name="view">The view to check.</param>
    /// <returns>True when a close of the view is in progress.</returns>
    protected bool IsClosePending(IView view) => _closeCoordinator.IsPending(view);

    /// <summary>
    /// Returns directly owned views in close order.
    /// Return null for a view outside managed ownership.
    /// </summary>
    /// <param name="owner">The owner view.</param>
    /// <returns>The owned views, or null for a view outside managed ownership.</returns>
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
        INotifyPropertyChanged? ownerViewModel, TSettings settings,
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

    /// <summary>
    /// Presents a framework dialog on the UI thread.
    /// A multi-window host can bind the request to its destination before awaiting that window's presentation queue.
    /// </summary>
    /// <param name="ownerViewModel">The view model of the owner, or null.</param>
    /// <param name="settings">The settings of the framework dialog.</param>
    /// <param name="serialize">Whether to wait for other framework dialogs to close first.</param>
    /// <typeparam name="TSettings">The type of the dialog settings.</typeparam>
    /// <returns>The dialog result.</returns>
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

    /// <summary>
    /// Determines whether an ownerless framework dialog should use a host window.
    /// </summary>
    /// <param name="settings">The framework dialog settings.</param>
    /// <returns>True to use a host window when available.</returns>
    protected virtual bool UseFallbackOwner(DialogSettingsBase settings) => true;

    /// <inheritdoc />
    public abstract IView? FindViewByViewModel(INotifyPropertyChanged viewModel);

    /// <inheritdoc />
    public abstract IView? GetMainWindow();

    /// <inheritdoc />
    public virtual IView? GetDummyWindow() => null;
}
