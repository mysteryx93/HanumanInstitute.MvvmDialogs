#if NET6_0_OR_GREATER
using System.Runtime.CompilerServices;

namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Manages the page navigation of one window: its history, the page on display, Back, the window's close approval,
/// and the lifetime of its requests and dialogs. A platform navigation extends it to attach the window and its presenter.
/// It is the data context of the window's navigation layout, which can bind to CurrentViewModel, History and CanGoBack.
/// </summary>
/// <typeparam name="TPage">The platform page wrapper.</typeparam>
/// <typeparam name="TView">The platform view of a page.</typeparam>
/// <typeparam name="TTransition">The platform page animation.</typeparam>
public abstract class NavigationManagerBase<TPage, TView, TTransition> : INavigationSurface<TView>, INavigationManager<TPage>
    where TPage : NavigationEntry<TView>
    where TView : class
    where TTransition : class
{
    // The requests and dialogs of one attachment. Created on first use, canceled on detach, replaced on the next attach.
    private LifetimeState? _lifetime;
    private TTransition? _pageTransition;
    private INavigationPresenter<TTransition>? _presenter;
    private TView? _current;
    private bool _canGoBack;

    /// <summary>
    /// Creates the navigation of a window, to attach to its window or view.
    /// </summary>
    /// <param name="pageTransition">The default animation of a NavigationPresenter that declares none.</param>
    protected NavigationManagerBase(TTransition? pageTransition)
    {
        _pageTransition = pageTransition;
        Stack = new(this);
        Stack.HistoryChanged += StackHistoryChanged;
        Stack.TransitionChanged += (_, _) => OnCanGoBackChanged();
        CancellableActions.Changed += (_, _) => OnCanGoBackChanged();
    }

    /// <summary>
    /// Gets the dialogs open over the pages, such as message boxes and overlays. Back dismisses the newest one before closing a page.
    /// </summary>
    public CancellableActions CancellableActions { get; } = new();

    /// <summary>
    /// Gets the page stack. Pages and the dialog manager act on it directly.
    /// </summary>
    public NavigationStack<TPage, TView> Stack { get; }

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Raises PropertyChanged.
    /// </summary>
    /// <param name="propertyName">The name of the changed property.</param>
    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new(propertyName));

    private void StackHistoryChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(History));
        OnCanGoBackChanged();
    }

    /// <summary>
    /// Raises PropertyChanged for CanGoBack when its value differs from the last one reported.
    /// Call it when a state that CanGoBack reads changes.
    /// </summary>
    protected void OnCanGoBackChanged()
    {
        var value = CanGoBack;
        if (value != _canGoBack)
        {
            _canGoBack = value;
            OnPropertyChanged(nameof(CanGoBack));
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<INotifyPropertyChanged> History => Stack.History;

    /// <inheritdoc />
    public TPage? CurrentPage => Stack.Current;

    /// <inheritdoc />
    public bool IsOpen(TPage page) => Stack.IsOpen(page);

    /// <inheritdoc />
    public TPage? FindOpenView(INotifyPropertyChanged viewModel) => Stack.FindOpenView(viewModel);

    /// <summary>
    /// Gets the first page, or null when no page is open. Discarding the first page makes the next page the first.
    /// </summary>
    public TPage? FirstView => Stack.First;

    /// <summary>
    /// Gets whether a window or view is attached.
    /// </summary>
    public bool IsAttached { get; private set; }

    private LifetimeState Lifetime => _lifetime ?? StartLifetime();

    // Starts the requests and dialogs of one attachment.
    private LifetimeState StartLifetime()
    {
        var lifetime = new LifetimeState(this);
        _lifetime = lifetime;
        lifetime.Dialogs = new(DialogsWaitForReady ? lifetime.Ready.Task : Task.CompletedTask, lifetime.Source.Token);
        OnLifetimeStarted(lifetime.Ready.Task, lifetime.Source.Token);
        return lifetime;
    }

    /// <summary>
    /// Called when an attachment's lifetime starts, to create the platform's presenters of that lifetime.
    /// </summary>
    /// <param name="ready">Completes when the attached view is ready, or is canceled on detach.</param>
    /// <param name="lifetime">Canceled when the view detaches.</param>
    protected virtual void OnLifetimeStarted(Task ready, CancellationToken lifetime)
    {
    }

    /// <summary>
    /// Gets whether framework dialogs wait until the attached view is ready. A platform whose own presenter waits returns false.
    /// </summary>
    protected virtual bool DialogsWaitForReady => true;

    /// <summary>
    /// Gets the cancellation signal of the current attachment, canceled when the view detaches.
    /// </summary>
    public CancellationToken LifetimeToken => Lifetime.Source.Token;

    /// <summary>
    /// Gets a task that completes when the attached view is ready to present pages and dialogs.
    /// </summary>
    public Task Ready => Lifetime.Ready.Task;

    /// <summary>
    /// Gets the presenter of dialogs in this window.
    /// </summary>
    public NavigationDialogPresenter Dialogs => Lifetime.Dialogs!;

    /// <summary>
    /// Shares the window's cancellation signal with an add-on dialog.
    /// </summary>
    /// <param name="owner">The dialog's owner.</param>
    /// <returns>A lifetime canceled when the owner or the window closes.</returns>
    public DialogLifetime ObserveLifetime(IView owner) => new(owner, LifetimeToken);

    /// <summary>
    /// Marks the attached view ready to present pages and dialogs.
    /// </summary>
    protected void SetReady() => Lifetime.Ready.TrySetResult(true);

    /// <summary>
    /// Throws when the view detached, until another view attaches.
    /// </summary>
    /// <exception cref="OperationCanceledException">The view detached.</exception>
    protected void ThrowIfDetached() => LifetimeToken.ThrowIfCancellationRequested();

    /// <summary>
    /// Starts attaching a view: detaches the previous one and starts a new lifetime.
    /// The platform then subscribes to its view, and calls EndAttach.
    /// </summary>
    protected void BeginAttach()
    {
        DetachView();
        if (_lifetime?.Source.IsCancellationRequested == true)
        {
            StartLifetime();
        }
        _presenter = null;
    }

    /// <summary>
    /// Completes attaching a view, and displays the current page in its presenter.
    /// </summary>
    /// <param name="transition">The handler of page transitions in the view, or null to present pages immediately.</param>
    protected void EndAttach(INavigationTransition? transition)
    {
        Stack.Transition = transition;
        Stack.GetFallbackTransition = _presenter is { } presenter && ReferenceEquals(transition, presenter)
            ? () => presenter.PageTransition ?? DefaultPageTransition
            : null;
        IsAttached = true;
        OnCurrentViewChanged(_current, _current);
    }

    /// <inheritdoc />
    public event EventHandler? WindowClosed;

    /// <summary>
    /// Detaches the navigation and raises WindowClosed. The platform calls it when the attached window closes.
    /// </summary>
    protected void OnWindowClosed()
    {
        if (!IsAttached)
        {
            return;
        }
        try
        {
            DetachView();
        }
        catch (Exception error) when (Stack.Logger.LogHandlerFailure(error, "Window closed"))
        {
        }
        finally
        {
            WindowClosed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Cancels this window's requests and closes its pages. The dialog manager calls it when the window closes.
    /// </summary>
    public void DetachView()
    {
        if (!IsAttached)
        {
            return;
        }
        IsAttached = false;
        OnDetaching();
        Stack.Transition = null;
        Stack.GetFallbackTransition = null;
        var lifetime = Lifetime;
        lifetime.Source.Cancel();
        lifetime.Ready.TrySetCanceled();
        try
        {
            Stack.Clear();
        }
        finally
        {
            OnDetached();
            // A page's close callback may already have attached a replacement view.
            if (!IsAttached)
            {
                _presenter = null;
            }
        }
    }

    /// <summary>
    /// Called when the view detaches, before its pages close, to unsubscribe from the view.
    /// </summary>
    protected abstract void OnDetaching();

    /// <summary>
    /// Called after the pages of a detached view closed.
    /// </summary>
    protected virtual void OnDetached()
    {
    }

    /// <summary>
    /// Gets or sets the presenter that displays the pages, or null when the view handles transitions itself.
    /// A presenter without an override uses the navigation's PageTransition.
    /// </summary>
    protected INavigationPresenter<TTransition>? Presenter
    {
        get => _presenter;
        set
        {
            _presenter = value;
            if (value != null)
            {
                value.PageTransition ??= _pageTransition;
            }
        }
    }

    /// <summary>
    /// Gets or sets this host's transition override. Null uses the dialog manager's default.
    /// A view that handles transitions itself through INavigationTransition ignores it.
    /// </summary>
    public TTransition? PageTransition
    {
        get => _presenter == null ? _pageTransition : _presenter.PageTransition;
        set
        {
            _pageTransition = value;
            if (_presenter != null)
            {
                _presenter.PageTransition = value;
            }
        }
    }

    /// <summary>
    /// Gets the dialog manager's current default animation, or null to present immediately.
    /// </summary>
    protected virtual TTransition? DefaultPageTransition => null;

    /// <summary>
    /// Gets or sets the page on display. A layout without a presenter can bind to it.
    /// Assigning another view of an open page's view model makes it that page's view.
    /// </summary>
    public TView? CurrentView
    {
        get => _current;
        set
        {
            if (value != null && GetViewModel(value) is { } model && Stack.FindOpenView(model) is { } page && page.Ref != value)
            {
                page.Ref = value;
            }
            var previous = _current;
            _current = value;
            if (!ReferenceEquals(previous, value))
            {
                OnPropertyChanged(nameof(CurrentView));
                OnPropertyChanged(nameof(CurrentViewModel));
            }
            OnCurrentViewChanged(previous, value);
            OnCanGoBackChanged();
        }
    }

    /// <summary>
    /// Gets the view model of the page on display.
    /// </summary>
    public INotifyPropertyChanged? CurrentViewModel => _current == null ? null : GetViewModel(_current);

    /// <summary>
    /// Returns the view model of a view: its data context.
    /// </summary>
    /// <param name="view">The view.</param>
    /// <returns>The view model, or null.</returns>
    protected abstract INotifyPropertyChanged? GetViewModel(TView view);

    /// <summary>
    /// Called when CurrentView is set, and when a view attaches, to display the view in the presenter.
    /// </summary>
    /// <param name="previous">The view previously on display.</param>
    /// <param name="current">The view to display.</param>
    protected virtual void OnCurrentViewChanged(TView? previous, TView? current) => Presenter?.Display(current);

    /// <inheritdoc />
    public bool IsCurrent(TPage page) => page.Ref is { } view && ReferenceEquals(view, _current);

    /// <summary>
    /// Gets or sets the dialog manager that supplies the default cache mode and history action to pages, their close decisions,
    /// and the logger for navigation events.
    /// </summary>
    public IDialogManager? DialogManager
    {
        get => _dialogManager;
        set
        {
            _dialogManager = value;
            Stack.Logger = value?.Logger;
        }
    }
    private IDialogManager? _dialogManager;

    /// <summary>
    /// Shows a page immediately without a transition.
    /// </summary>
    /// <param name="page">The page to show.</param>
    /// <param name="history">How the page changes Back history.</param>
    /// <exception cref="OperationCanceledException">The view detached.</exception>
    public void Show(TPage page, NavigationAction history)
    {
        ThrowIfDetached();
        ValidatePage(page);
        Stack.Show(page, history);
    }

    /// <summary>
    /// Shows a page and waits until it is presented.
    /// </summary>
    /// <param name="page">The page to show.</param>
    /// <param name="source">The requesting view, or null.</param>
    /// <param name="history">How the page changes Back history.</param>
    /// <param name="cancellationToken">Cancels the request before presentation.</param>
    /// <returns>A task that completes after presentation.</returns>
    /// <exception cref="OperationCanceledException">The request was canceled, or the view detached, before presentation.</exception>
    public async Task ShowAsync(TPage page, IView? source, NavigationAction history, CancellationToken cancellationToken)
    {
        ThrowIfDetached();
        ValidatePage(page);
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(LifetimeToken, cancellationToken);
        await Stack.ShowAsync(page, source, history, lifetime.Token).ConfigureAwait(true);
    }

    /// <summary>
    /// Checks that a page can be shown in the history. Throws when the platform shows that kind of page only as a modal.
    /// </summary>
    /// <param name="page">The page to show.</param>
    protected virtual void ValidatePage(TPage page)
    {
    }

    /// <summary>
    /// Shows a modal page and waits until it closes.
    /// </summary>
    /// <param name="page">The modal page.</param>
    /// <param name="owner">The owner of the page.</param>
    /// <returns>A task that completes when the page closes.</returns>
    /// <exception cref="OperationCanceledException">The view detached.</exception>
    public virtual Task ShowDialogAsync(TPage page, IView owner)
    {
        ThrowIfDetached();
        return Stack.ShowDialogAsync(page, owner);
    }

    /// <summary>
    /// Brings the page forward as a Show does: it moves to the top of the history, above the pages it was under,
    /// and the history action applies. A request during a page change starts once that change finishes.
    /// Its window comes forward too. A page that owns an open modal stays in place.
    /// </summary>
    /// <param name="page">The page to bring forward.</param>
    /// <param name="history">How the page changes Back history.</param>
    /// <returns>True when the page is in front or will come forward.</returns>
    public bool Activate(TPage page, NavigationAction history)
    {
        if (!Stack.Activate(page.ViewModel, history))
        {
            return false;
        }
        ActivateWindow();
        return true;
    }

    /// <summary>
    /// Brings the window forward. Activate calls it once the page comes forward.
    /// </summary>
    protected virtual void ActivateWindow()
    {
    }

    /// <summary>
    /// Requests closure of a page. Closing the first page closes the window, once every page approves.
    /// </summary>
    /// <param name="page">The page to close.</param>
    /// <returns>A task that completes when the request is decided.</returns>
    public Task CloseAsync(TPage page) =>
        HasWindow && ReferenceEquals(page, FirstView) ? Lifetime.CloseApproval.RequestCloseAsync() : Stack.RequestCloseAsync(page);

    /// <summary>
    /// Gets whether the attached view is a window that closes with its first page.
    /// </summary>
    protected virtual bool HasWindow => true;

    /// <summary>
    /// Closes the attached window. The close approval calls it once every page approves.
    /// </summary>
    protected abstract void CloseWindow();

    /// <summary>
    /// Handles the window's closing event. A decision that completes at once lets the event close the window or cancels it.
    /// Otherwise the event is canceled, and the window closes once the pages approve.
    /// </summary>
    /// <returns>True to cancel the platform's close.</returns>
    protected bool OnWindowClosing() => Lifetime.CloseApproval.OnClosing();

    // Asks every page to approve closure, from the top of the stack down, and closes the window once they approve.
    // The dialog service and the window's closing event share this decision. It ends with its attachment.
    private class CloseApproval(NavigationManagerBase<TPage, TView, TTransition> navigation, CancellationToken lifetime)
        : WindowCloseApproval
    {
        protected override Task<bool> ConfirmCloseAsync() => navigation.Stack.ConfirmCloseAllAsync();

        protected override void CloseWindow() => navigation.CloseWindow();

        protected override bool CanClose => navigation.IsAttached && navigation.HasWindow && !lifetime.IsCancellationRequested;

        protected override ILogger? Logger => navigation.Stack.Logger;
    }

    /// <inheritdoc />
    public virtual bool CanGoBack => CancellableActions.Any || Stack.CanGoBack;

    /// <summary>
    /// Gets whether Back input belongs to this navigation: a dialog can be dismissed or a page can close.
    /// It stays true during a page animation, so the platform does not leave the app.
    /// </summary>
    protected virtual bool ClaimsBack => CancellableActions.Any || Stack.CanPop;

    /// <inheritdoc />
    /// <remarks>The newest dialog in CancellableActions is dismissed first.</remarks>
    public virtual Task<bool> GoBackAsync() =>
        DismissDialog(post: false) ? Task.FromResult(true) : Stack.GoBackAsync();

    /// <summary>
    /// Dismisses the newest dialog in CancellableActions. Back calls it before closing a page.
    /// </summary>
    /// <param name="post">Whether to dismiss after the current platform event returns, as Android requires.</param>
    /// <returns>True when a dialog was dismissed or is being dismissed.</returns>
    protected bool DismissDialog(bool post)
    {
        if (!CancellableActions.CancelLast(post))
        {
            return false;
        }
        Stack.Logger?.BackDismissedDialog();
        return true;
    }

    /// <inheritdoc />
    public Task<bool> GoBackAsync(INotifyPropertyChanged target) => Stack.GoBackAsync(target);

    /// <summary>
    /// Handles Back input from the platform: a key, a mouse button or the system Back button.
    /// </summary>
    /// <returns>True when this navigation claimed the input.</returns>
    protected bool OnBackInput()
    {
        if (!ClaimsBack)
        {
            return false;
        }
        GoBackFromInput();
        return true;
    }

    /// <summary>
    /// Goes back in response to Back input. OnBackInput calls it after claiming the input.
    /// </summary>
    /// <returns>True when a page closed or a dialog was dismissed.</returns>
    protected virtual Task<bool> GoBackFromInputAsync() =>
        DismissDialog(post: true) ? Task.FromResult(true) : GoBackAsync();

    // Back input has no caller to receive a failure, so it is logged before surfacing on the UI thread.
    private async void GoBackFromInput()
    {
        try
        {
            await GoBackFromInputAsync().ConfigureAwait(true);
        }
        catch (Exception error) when (Stack.Logger.LogHandlerFailure(error, "Back request"))
        {
        }
    }

    // The signals and dialogs of one attachment.
    private class LifetimeState(NavigationManagerBase<TPage, TView, TTransition> navigation)
    {
        public CancellationTokenSource Source { get; } = new();

        public TaskCompletionSource<bool> Ready { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public NavigationDialogPresenter? Dialogs { get; set; }

        public CloseApproval CloseApproval => _closeApproval ??= new(navigation, Source.Token);
        private CloseApproval? _closeApproval;
    }
}
#endif
