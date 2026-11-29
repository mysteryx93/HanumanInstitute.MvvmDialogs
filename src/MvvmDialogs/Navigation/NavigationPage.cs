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

    internal ViewDefinition ViewDef { get; set; }

    // Gets the type of the live control or the type recorded in its view definition.
    internal Type ViewType => Ref?.GetType() ?? ViewDef.ViewType;

    internal TaskCompletionSource<bool>? Completion { get; set; }
    internal Task<bool>? PendingClose { get; set; }
    internal bool IsConfirming { get; private set; }

    // Creates or reuses the page content and binds its model.
    protected internal TView Realize()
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

    // Assigns the model to the platform view.
    protected abstract void Bind(TView view, INotifyPropertyChanged model);

    /// <summary>
    /// Identifies the page awaiting the modal result.
    /// </summary>
    public IView? Owner { get; set; }

    /// <summary>
    /// Gets the live view while it remains reachable by the host.
    /// </summary>
    public TView? Ref
    {
        get => _ref != null && _ref.TryGetTarget(out var view) ? view : null;
        internal set => _ref = value is null ? null : new WeakReference<TView>(value);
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

    // Raises the wrapper event and delivers the ViewModel callback on its first presentation.
    internal void NotifyLoaded()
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

    internal void NotifyClosed(bool notifyModel = true)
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

    // Keep the logical owner in place while its confirmation view is open.
    internal async Task<bool> ConfirmAsync()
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

    // Asks the host to evaluate the model's close decision.
    protected abstract Task<bool> ConfirmCloseAsync();

    // A second wrapper can supply its own close policy for the same live view.
    internal virtual bool HasSeparateCloseHandler(NavigationPage<TView> page) => false;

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

    // Requests closure through this page's host.
    protected abstract Task CloseAsync();

    /// <inheritdoc />
    public abstract bool IsEnabled { get; set; }
    /// <inheritdoc />
    public abstract bool IsVisible { get; }
    /// <inheritdoc />
    public bool ClosingConfirmed { get; set; }
}
