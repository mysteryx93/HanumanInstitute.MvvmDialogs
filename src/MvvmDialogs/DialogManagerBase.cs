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
    /// <remarks>Starts as Push. A platform with another default sets it in its constructor.</remarks>
    public NavigationAction DefaultNavigationAction { get; set; } = NavigationAction.Push;

    /// <inheritdoc />
    /// <remarks>Starts as WeakCache. A platform with another default sets it in its constructor.</remarks>
    public NavigationViewCacheMode DefaultViewCacheMode { get; set; } = NavigationViewCacheMode.WeakCache;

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
    public virtual void Show(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel, NavigationAction? history = null)
    {
        if (IsDesignMode)
        {
            return;
        }
        DispatchSync(() =>
        {
            var owner = FindViewByViewModelOrThrow(ownerViewModel);
            var presentation = ShowViewAsync(owner, viewModel, LocateView(viewModel, ownerViewModel), history ?? DefaultNavigationAction, CancellationToken.None);
            if (presentation.IsCompleted)
            {
                presentation.GetAwaiter().GetResult();
            }
            else
            {
                ObservePresentation(presentation, viewModel);
            }
        });
    }

    // Show returns before a transition ends, so a later failure is logged and surfaces on the UI thread.
    // Cancellation means the owner or the host closed first, which needs no report.
    private async void ObservePresentation(Task presentation, INotifyPropertyChanged viewModel)
    {
        try
        {
            await presentation.ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception error)
        {
            Logger?.ShowFailed(error, viewModel.GetType());
            throw;
        }
    }

    /// <inheritdoc />
    public Task ShowAsync(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel, NavigationAction? history = null) =>
        ShowAsync(ownerViewModel, viewModel, history, CancellationToken.None);

    /// <inheritdoc />
    public async Task ShowAsync(
        INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel,
        NavigationAction? history, CancellationToken cancellationToken)
    {
        if (IsDesignMode)
        {
            return;
        }
        await DispatchAsync(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            var owner = FindViewByViewModelOrThrow(ownerViewModel);
            return ShowViewAsync(owner, viewModel, LocateView(viewModel, ownerViewModel), history ?? DefaultNavigationAction, cancellationToken);
        }).Unwrap();
    }

    /// <inheritdoc />
    /// <remarks>Hosts without page navigation, such as desktop windows, return null.</remarks>
    public virtual INavigationHistory? GetNavigation(INotifyPropertyChanged ownerViewModel) => null;

    /// <summary>
    /// Shows a located modeless view on the UI thread. A navigation page awaits its host's transition.
    /// A request made during another page change starts once that change finishes.
    /// Show calls it without waiting.
    /// </summary>
    /// <param name="owner">The registered owner, or null.</param>
    /// <param name="viewModel">The view model to present.</param>
    /// <param name="definition">The located view.</param>
    /// <param name="history">How the destination changes Back history.</param>
    /// <param name="token">Cancels the request.</param>
    protected virtual async Task ShowViewAsync(
        IView? owner, INotifyPropertyChanged viewModel,
        ViewDefinition definition, NavigationAction history, CancellationToken token)
    {
        var view = CreateDialog(viewModel, definition);
        // A host that opens windows handles NewWindow before this point; a page here can only navigate in place.
        if (history == NavigationAction.NewWindow && view is INavigationPresentation)
        {
            throw new NotSupportedException("This host can't open another window.");
        }
        var registration = RegisterView(viewModel, view, owner);
        try
        {
            if (view is INavigationPresentation page)
            {
                await page.ShowAsync(owner, history, token);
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
        Logger?.ViewLocated(viewDef.ViewType, viewModel.GetType(), ownerViewModel?.GetType());
        return viewDef;
    }

    /// <summary>
    /// Resolves the layout view mapped to a window's navigation model, such as NavigationManagerView, which surrounds the pages.
    /// The navigation becomes its data context.
    /// </summary>
    /// <param name="navigation">The navigation of the window.</param>
    /// <returns>The layout definition, or null when the view locator maps none.</returns>
    public ViewDefinition? LocateNavigationView(INavigationHistory navigation)
    {
        ViewDefinition layout;
        try
        {
            layout = ViewLocator.Locate(navigation);
        }
        // Preserve the missing-view convention for custom locators.
        catch (TypeLoadException ex) when (ex is not ViewLocatorMappings.MappingLoadException)
        {
            return null;
        }
        Logger?.ViewLocated(layout.ViewType, navigation.GetType(), null);
        return layout;
    }

    /// <summary>
    /// Resolves the custom window mapped to a window's navigation model, such as NavigationManagerWindow, where the platform has windows.
    /// The window displays the layout, or the pages directly.
    /// </summary>
    /// <param name="navigation">The navigation of the window.</param>
    /// <returns>The window definition, or null when the view locator maps none.</returns>
    public ViewDefinition? LocateNavigationWindow(INavigationHistory navigation)
    {
        if ((ViewLocator as INavigationWindowLocator)?.LocateNavigationWindow(navigation) is not { } window)
        {
            return null;
        }
        Logger?.ViewLocated(window.ViewType, navigation.GetType(), null);
        return window;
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
        await DispatchAsync(async () =>
        {
            ThrowIfModalModelIsOpen(viewModel);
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

            Logger?.ModalClosed(viewDef.ViewType, viewModel.DialogResult);
        }).Unwrap();
    }

    /// <summary>
    /// Rejects a modal request for a model that already has an open view.
    /// Call on the UI thread before creating or registering the modal view.
    /// </summary>
    protected void ThrowIfModalModelIsOpen(IModalDialogViewModel viewModel)
    {
        if (FindViewByViewModel(viewModel) != null)
        {
            throw new InvalidOperationException("The view model is already open.");
        }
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
    /// Dispatches an action to the UI thread: runs it at once on the UI thread, or queues it from another thread without waiting.
    /// </summary>
    /// <param name="action">The action to execute on the UI thread.</param>
    protected abstract void Dispatch(Action action);

    /// <summary>
    /// Runs the action on the UI thread and returns its errors to the caller.
    /// Only the calling worker waits. Page transitions can continue after the action returns.
    /// </summary>
    protected virtual void DispatchSync(Action action) =>
        DispatchAsync(() =>
        {
            action();
            return true;
        }).GetAwaiter().GetResult();

    /// <inheritdoc />
    public virtual Task<TResult> DispatchAsync<TResult>(Func<TResult> action)
    {
        action.CheckNotNull();
        var completion = new TaskCompletionSource<TResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            Dispatch(() =>
            {
                try
                {
                    completion.SetResult(action());
                }
                // The callback threw while running on the UI thread.
                catch (Exception error)
                {
                    completion.SetException(error);
                }
            });
        }
        // The dispatcher threw while submitting the callback.
        catch (Exception error)
        {
            completion.TrySetException(error);
        }
        return completion.Task;
    }

    /// <summary>
    /// Awaits a modal view within its host's lifetime.
    /// </summary>
    /// <param name="view">The modal view.</param>
    /// <param name="owner">The owner of the modal view.</param>
    protected virtual Task PresentModalViewAsync(IView view, IView owner) => view.ShowDialogAsync(owner);

    /// <inheritdoc />
    public virtual IDisposable RegisterView(INotifyPropertyChanged viewModel, IView dialog, IView? owner = null)
    {
        _registeredViews.Add(dialog);
        return SubscribeToViewEvents(viewModel, dialog, forwardLoadedAndClosed: true, unregister: () => _registeredViews.Remove(dialog));
    }

    private readonly List<IView> _registeredViews = [];

    /// <summary>
    /// Finds a registered view that the platform cannot discover through its native windows.
    /// </summary>
    protected IView? FindRegisteredView(INotifyPropertyChanged viewModel) =>
        _registeredViews.FindLast(view => ReferenceEquals(view.ViewModel, viewModel));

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
    protected IDisposable SubscribeToNavigationEvents(INotifyPropertyChanged viewModel, IView page, Action? unregister = null) =>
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
    /// Handles a native closing event by closing the managed descendants before the owner.
    /// A failure is logged, then surfaces on the UI thread.
    /// </summary>
    /// <param name="owner">The view whose native window is closing.</param>
    /// <param name="closing">The native closing request.</param>
    protected async void CloseBranch(IView owner, CancelEventArgs closing)
    {
        try
        {
            await CloseBranchAsync(owner, closing);
        }
        catch (Exception error) when (Logger.LogHandlerFailure(error, "Window closing"))
        {
        }
    }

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
        try
        {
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
        catch (Exception error) when (Logger.LogHandlerFailure(error, "Window closing"))
        {
        }
    }

    /// <inheritdoc />
    public Task<bool> ConfirmViewClosingAsync(IView dialog) => _closeCoordinator.ConfirmClosingAsync(dialog, null);

    private readonly SemaphoreSlim _semaphoreShow = new(1);

    /// <inheritdoc />
    public virtual async Task<object?> ShowFrameworkDialogAsync<TSettings>(INotifyPropertyChanged? ownerViewModel, TSettings settings)
        where TSettings : DialogSettingsBase
    {
        if (IsDesignMode)
        {
            return null;
        }

        var serialize = !AllowConcurrentDialogs;
        Logger?.FrameworkDialogOpening(settings.GetType(), settings.Title);
        var result = await DispatchAsync(() => PresentFrameworkDialogAsync(ownerViewModel, settings, serialize)).Unwrap().ConfigureAwait(true);
        Logger?.FrameworkDialogClosed(settings.GetType(), FormatDialogResult(result));
        return result;
    }

    /// <summary>
    /// Describes a framework dialog result for the log. Storage items show their name, and collections list their items.
    /// </summary>
    /// <param name="result">The dialog result.</param>
    /// <returns>The text to log, or null for no result.</returns>
    protected static string? FormatDialogResult(object? result) => result switch
    {
        IDialogStorageItem item => item.Name,
        string text => text,
        IEnumerable items => "[" + string.Join(", ", items.Cast<object?>().Select(FormatDialogResult)) + "]",
        _ => result?.ToString()
    };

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
