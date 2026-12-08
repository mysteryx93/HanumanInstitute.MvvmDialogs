namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Holds the model, view lifetime and pending result for a page in a single navigation host.
/// </summary>
public abstract class NavigationPage<TView> : IView
    where TView : class
{
    /// <inheritdoc />
    public void Initialize(INotifyPropertyChanged viewModel, ViewDefinition viewDef)
    {
        _loadNotification = null;
        Ref = null;
        ViewModel = viewModel;
        ViewDef = viewDef;
    }

    /// <inheritdoc />
    public void InitializeExisting(INotifyPropertyChanged viewModel, object view)
    {
        _loadNotification = null;
        ViewModel = viewModel;
        Ref = (TView)view;
        var viewType = view.GetType();
        var supplied = _ref!;
        ViewDef = new(
            viewType,
            () =>
                supplied.TryGetTarget(out var target) ? target : Activator.CreateInstance(viewType)!);
    }

    /// <summary>
    /// Gets or sets how this opening retains its inactive view.
    /// </summary>
    internal NavigationCacheMode CacheView
    {
        get => _cacheView;
        set
        {
            _retainedView = value == NavigationCacheMode.StrongCache ? Ref : null;
            _cacheView = value;
        }
    }
    private NavigationCacheMode _cacheView = NavigationCacheMode.WeakCache;
    private TView? _retainedView;

    /// <summary>
    /// Releases the inactive native view while keeping the logical opening and its model.
    /// </summary>
    public virtual void ReleaseView() => Ref = null;

    /// <summary>
    /// Prepares a native view before the current page is retired.
    /// </summary>
    /// <param name="view">The view being revealed.</param>
    public virtual void PrepareToReveal(TView view) { }

    /// <summary>
    /// Gets the definition used to create the page view.
    /// </summary>
    public ViewDefinition ViewDef { get; private set; }

    /// <summary>
    /// Gets the type of the live view or its registered view type.
    /// </summary>
    public Type ViewType => Ref?.GetType() ?? ViewDef.ViewType;

    internal TaskCompletionSource<bool>? Completion { get; set; }
    internal Task<bool>? PendingClose { get; set; }
    /// <summary>
    /// Gets whether the page is waiting for a close decision.
    /// </summary>
    public bool IsConfirming { get; private set; }

    /// <summary>
    /// Creates or reuses the page content and binds its model.
    /// </summary>
    /// <returns>The page content.</returns>
    public TView Realize()
    {
        var view = Ref;
        if (view == null)
        {
            view = (TView)ViewDef.Create();
            Ref = view;
        }
        Bind(view, ViewModel);
        return view;
    }

    /// <summary>
    /// Assigns the model to the platform view.
    /// </summary>
    /// <param name="view">The page content.</param>
    /// <param name="model">The page's view model.</param>
    protected abstract void Bind(TView view, INotifyPropertyChanged model);

    /// <summary>
    /// Identifies the page awaiting the modal result.
    /// </summary>
    public IView? Owner { get; set; }

    /// <summary>
    /// Gets the live or cached view.
    /// </summary>
    public TView? Ref
    {
        get => _retainedView ?? (_ref != null && _ref.TryGetTarget(out var view) ? view : null);
        set
        {
            _ref = value is null ? null : new WeakReference<TView>(value);
            _retainedView = CacheView == NavigationCacheMode.StrongCache ? value : null;
        }
    }
    private WeakReference<TView>? _ref;

    /// <inheritdoc />
    public abstract object RefObj { get; }

    /// <inheritdoc />
    public event EventHandler? Loaded;

    /// <summary>
    /// Navigation awaits the close decision before removing the page.
    /// </summary>
    public event EventHandler<CancelEventArgs>? Closing { add { } remove { } }

    /// <inheritdoc />
    public event EventHandler? Closed;

    /// <inheritdoc />
    public INotifyPropertyChanged ViewModel { get; private set; } = null!;

    private LoadNotification? _loadNotification;

    // Shares the pending or delivered load notification when replacing an open wrapper.
    internal void ContinueOpeningFrom(NavigationPage<TView> previous) =>
        _loadNotification = previous.GetLoadNotification();

    /// <summary>
    /// Raises the loaded event and delivers the model callback once per opening.
    /// </summary>
    public void NotifyLoaded()
    {
        var notification = GetLoadNotification();
        Loaded?.Invoke(this, EventArgs.Empty);
        notification?.Invoke();
    }

    // Delivers the ViewModel callback if this is the opening's first presentation.
    internal void NotifyModelLoaded() => GetLoadNotification()?.Invoke();

    // Allocate only for models that request the callback.
    private LoadNotification? GetLoadNotification() =>
        ViewModel is IViewLoaded model ? _loadNotification ??= new(model) : null;

    /// <summary>
    /// Releases the view and raises the closed event for this opening.
    /// </summary>
    /// <param name="notifyModel">Whether to notify the model of closure.</param>
    public void NotifyClosed(bool notifyModel = true)
    {
        var view = ReleaseStrongReference();
        try
        {
            if (notifyModel)
            {
                _loadNotification?.Cancel();
            }
            _loadNotification = null;
            Closed?.Invoke(this, EventArgs.Empty);
            if (notifyModel && ViewModel is IViewClosed vm)
            {
                vm.OnClosed();
            }
        }
        finally
        {
            // Closing callbacks can still inspect the view while it is being retired.
            GC.KeepAlive(view);
        }
    }

    /// <summary>
    /// Drops the strong reference when an opening ends and returns the view it retained.
    /// </summary>
    internal TView? ReleaseStrongReference()
    {
        var view = _retainedView;
        _retainedView = null;
        return view;
    }

    // Replacement wrappers share the notification, including during reentrant presentation.
    private class LoadNotification(IViewLoaded model)
    {
        private bool _handled;

        // Claim the notification before application code can present the model again.
        public void Invoke()
        {
            if (_handled)
            {
                return;
            }
            _handled = true;
            model.OnLoaded();
        }

        // A wrapper event can close the opening before the ViewModel callback runs.
        public void Cancel() => _handled = true;
    }

    /// <summary>
    /// Requests a close decision while tracking the confirmation state.
    /// </summary>
    /// <returns>Whether the page may close.</returns>
    public async Task<bool> ConfirmAsync()
    {
        IsConfirming = true;
        try
        {
            return await ConfirmCloseAsync();
        }
        finally
        {
            IsConfirming = false;
            ClosingConfirmed = false;
        }
    }

    /// <summary>
    /// Asks the host to evaluate the model's close decision.
    /// </summary>
    /// <returns>True when the page may close.</returns>
    protected abstract Task<bool> ConfirmCloseAsync();

    /// <summary>
    /// Determines whether another wrapper has a separate close policy for the same view.
    /// </summary>
    /// <param name="page">The other wrapper for the view.</param>
    /// <returns>Whether the close policy is separate.</returns>
    public virtual bool HasSeparateCloseHandler(NavigationPage<TView> page) => false;

    /// <inheritdoc />
    public abstract void Show(IView? owner);

    /// <inheritdoc />
    public abstract Task ShowDialogAsync(IView owner);

    /// <inheritdoc />
    public abstract void Activate();

    /// <inheritdoc />
    public void Close()
    {
        var pending = CloseAsync();
        if (pending.IsCompleted)
        {
            pending.GetAwaiter().GetResult();
        }
        else
        {
            AwaitClose(pending);
        }

        static async void AwaitClose(Task task) => await task.ConfigureAwait(true);
    }

    /// <summary>
    /// Requests closure through this page's host.
    /// </summary>
    protected abstract Task CloseAsync();

    /// <inheritdoc />
    public abstract bool IsEnabled { get; set; }
    /// <inheritdoc />
    public abstract bool IsVisible { get; }
    /// <inheritdoc />
    public bool ClosingConfirmed { get; set; }
}
