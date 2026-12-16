namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Holds the model, view lifetime and pending result for a page in a single navigation host.
/// </summary>
public abstract class NavigationEntry<TView> : IView, DialogLifetime.IPage
    where TView : class
{
    /// <inheritdoc />
    public void Initialize(INotifyPropertyChanged viewModel, ViewDefinition viewDef)
    {
        _opening = null;
        Ref = null;
        ViewModel = viewModel;
        ViewDef = viewDef;
    }

    /// <inheritdoc />
    public void InitializeExisting(INotifyPropertyChanged viewModel, object view)
    {
        _opening = null;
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
    /// Reads how the view is retained while inactive: its declared mode, or the manager's default.
    /// </summary>
    /// <param name="view">The page content.</param>
    /// <returns>The cache mode to apply.</returns>
    protected virtual NavigationViewCacheMode GetViewCacheMode(TView view) => NavigationViewCacheMode.WeakCache;

    /// <summary>
    /// Reads the transition the view declares for its page.
    /// </summary>
    /// <param name="view">The page content.</param>
    /// <returns>The declared transition, or null to use the host's.</returns>
    protected virtual object? GetTransition(TView view) => null;

    /// <summary>
    /// Gets the transition the view declared when last read. It outlives a released view.
    /// </summary>
    public object? Transition { get; private set; }

    // Reads the view's declarations when it is realized, presented and made inactive,
    // so a value applied by styling after creation still counts.
    internal void ReadDeclarations(TView view)
    {
        ViewCacheMode = GetViewCacheMode(view);
        Transition = GetTransition(view);
    }

    /// <summary>
    /// Gets how this opening retains its inactive view, as the view declared when last read.
    /// </summary>
    public NavigationViewCacheMode ViewCacheMode
    {
        get => _viewCacheMode;
        internal set
        {
            _retainedView = value == NavigationViewCacheMode.StrongCache ? Ref : null;
            _viewCacheMode = value;
        }
    }
    private NavigationViewCacheMode _viewCacheMode = NavigationViewCacheMode.WeakCache;
    private TView? _retainedView;

    /// <summary>
    /// Releases the inactive native view while keeping the logical opening and its model.
    /// </summary>
    public virtual void ReleaseView() => Ref = null;

    /// <summary>
    /// Prepares a native view before it is displayed: when its page opens, once the page is open,
    /// and when it is revealed, before the current page is retired.
    /// </summary>
    /// <param name="view">The view being displayed.</param>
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
        ReadDeclarations(view);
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
            _retainedView = ViewCacheMode == NavigationViewCacheMode.StrongCache ? value : null;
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

    private Opening? _opening;
    private Opening CurrentOpening => _opening ??= new(ViewModel as IViewLoaded);

    // Replacing the wrapper keeps the load notification and outstanding dialogs with the opening.
    internal void ContinueOpeningFrom(NavigationEntry<TView> previous) =>
        _opening = previous.CurrentOpening;

    Action DialogLifetime.IPage.ObserveClosure(Action closed)
    {
        var opening = CurrentOpening;
        opening.Closed += closed;
        return () => opening.Closed -= closed;
    }

    /// <summary>
    /// Raises the loaded event and delivers the model callback once per opening.
    /// </summary>
    public void NotifyLoaded()
    {
        var opening = CurrentOpening;
        Loaded?.Invoke(this, EventArgs.Empty);
        opening.NotifyLoaded();
    }

    // Delivers the ViewModel callback if this is the opening's first presentation.
    internal void NotifyModelLoaded() => CurrentOpening.NotifyLoaded();

    /// <summary>
    /// Releases the view and raises the closed event for this opening.
    /// </summary>
    /// <param name="notifyModel">Whether to notify the model of closure.</param>
    public void NotifyClosed(bool notifyModel = true)
    {
        var view = ReleaseStrongReference();
        try
        {
            var opening = _opening;
            _opening = null;
            if (notifyModel)
            {
                opening?.Close();
            }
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

    // An opening ends when the model leaves history, even if several wrappers presented it.
    private class Opening(IViewLoaded? model)
    {
        public event Action? Closed;

        // Claim the notification before application code can present the model again.
        public void NotifyLoaded()
        {
            var pending = model;
            model = null;
            pending?.OnLoaded();
        }

        // A wrapper event can close the opening before the ViewModel callback runs.
        public void Close()
        {
            model = null;
            Closed?.Invoke();
        }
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
    /// Gets whether the navigation host animates this entry when opening or closing it as a modal.
    /// An entry shown by a native popup presenter can supply its own animation.
    /// </summary>
    public virtual bool UsesNavigationTransition => true;

    /// <inheritdoc />
    public abstract void Show(IView? owner);

    /// <inheritdoc />
    public abstract Task ShowDialogAsync(IView owner);

    /// <inheritdoc />
    public abstract bool Activate();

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
