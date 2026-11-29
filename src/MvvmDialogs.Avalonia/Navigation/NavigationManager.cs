using System.Runtime.CompilerServices;
using Avalonia.Interactivity;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Navigation;

/// <inheritdoc cref="INavigationManager"/>
public class NavigationManager : INotifyPropertyChanged, INavigationManager, INavigationSurface<UserControl>, IWeakEventSubscriber<EventArgs>
{
    // Keep observing closure after detachment without letting the host retain an abandoned navigation root.
    private static readonly WeakEvent<TopLevel, EventArgs> s_hostClosed = WeakEvent.Register<TopLevel>(
        static (top, handler) => top.Closed += handler,
        static (top, handler) => top.Closed -= handler);

    private readonly NavigationStack<ViewNavigationWrapper, UserControl> _stack;
    private readonly ViewClosingHandler? _closingHandler;
    private Control? _root;
    private TopLevel? _top;
    private Window? _confirmingRoot;
    private Window? _approvedRoot;

    /// <summary>
    /// Creates a navigation manager with an optional close handler.
    /// </summary>
    /// <param name="closingHandler">The handler that confirms page close requests.</param>
    public NavigationManager(ViewClosingHandler? closingHandler)
    {
        _closingHandler = closingHandler;
        _stack = new(this);
        CancellableActions.RegistrationsChanged.Subscribe(CancellableActions.RegistrationSource, this);
    }

    /// <inheritdoc />
    public IReadOnlyList<INotifyPropertyChanged> History => _stack.History;

    /// <inheritdoc />
    public void Launch(Control? customNavigationRoot = null)
    {
        var lifetime = Application.Current?.ApplicationLifetime;
        var root = lifetime switch
        {
            IClassicDesktopStyleApplicationLifetime => customNavigationRoot as Window ?? new NavigationRootWindow(),
            ISingleViewApplicationLifetime => customNavigationRoot ?? new NavigationRoot(),
            _ => customNavigationRoot
        };
        if (ReferenceEquals(root, _root))
        {
            return;
        }
        DetachHost();
        if (root == null)
        {
            return;
        }

        _root = root;
        root.DataContext = this;
        root.AttachedToVisualTree += RootAttached;
        root.DetachedFromVisualTree += RootDetached;
        if (root is Window window)
        {
            window.Closing += RootClosing;
        }
        SetTopLevel(TopLevel.GetTopLevel(root));
        if (lifetime is ISingleViewApplicationLifetime single)
        {
            single.MainView = root;
        }
        if (lifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = (Window)root;
        }
    }

    // Keep the navigation host open until its pages have approved closure.
    private async void RootClosing(object? sender, WindowClosingEventArgs e)
    {
        if (e.Cancel || sender is not Window window || ReferenceEquals(_approvedRoot, window))
        {
            return;
        }
        if (ReferenceEquals(_confirmingRoot, window))
        {
            e.Cancel = true;
            return;
        }

        _confirmingRoot = window;
        try
        {
            var decision = _stack.ConfirmCloseAllAsync();
            if (decision.IsCompletedSuccessfully)
            {
                e.Cancel = !decision.Result;
                return;
            }
            e.Cancel = true;
            if (await decision && ReferenceEquals(_root, window))
            {
                _approvedRoot = window;
                try
                {
                    window.Close();
                }
                finally
                {
                    _approvedRoot = null;
                }
            }
        }
        finally
        {
            if (ReferenceEquals(_confirmingRoot, window))
            {
                _confirmingRoot = null;
            }
        }
    }

    private void RootAttached(object? sender, VisualTreeAttachmentEventArgs e) => SetTopLevel(TopLevel.GetTopLevel(_root));
    private void RootDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (_top != null)
        {
            _top.BackRequested -= BackRequested;
        }
    }

    private void SetTopLevel(TopLevel? top)
    {
        if (_top != null)
        {
            _top.BackRequested -= BackRequested;
            s_hostClosed.Unsubscribe(_top, this);
        }
        _top = top;
        if (_top != null)
        {
            s_hostClosed.Subscribe(_top, this);
            _top.BackRequested += BackRequested;
        }
    }

    private void DetachHost()
    {
        if (_root == null)
        {
            return;
        }
        SetTopLevel(null);
        _root.AttachedToVisualTree -= RootAttached;
        _root.DetachedFromVisualTree -= RootDetached;
        if (_root is Window window)
        {
            window.Closing -= RootClosing;
        }
        if (ReferenceEquals(_root.DataContext, this))
        {
            _root.DataContext = null;
        }
        _root = null;
        _stack.Clear();
    }

    private object BackScope => (object?)TopLevel.GetTopLevel(_root) ?? _root ?? (object?)CurrentView ?? this;

    /// <inheritdoc />
    public bool CanGoBack => _stack.CanPop || CancellableActions.CanCancel(BackScope);

    void IWeakEventSubscriber<EventArgs>.OnEvent(object? sender, WeakEvent ev, EventArgs e)
    {
        if (ev == s_hostClosed)
        {
            try
            {
                DetachHost();
            }
            catch (Exception error)
            {
                Dispatcher.UIThread.Post(ExceptionDispatchInfo.Capture(error).Throw);
            }
        }
        else
        {
            OnPropertyChanged(nameof(CanGoBack));
        }
    }

    private async void BackRequested(object? sender, RoutedEventArgs e)
    {
        // Claim Back before the platform event returns. Dismiss popups after dispatch.
        if (!e.Handled && CanGoBack)
        {
            e.Handled = true;
            if (!CancellableActions.CancelLast(BackScope, post: true))
            {
                await _stack.GoBackAsync();
            }
        }
    }

    /// <inheritdoc />
    public Task<bool> GoBackAsync() =>
        CancellableActions.CancelLast(BackScope) ? Task.FromResult(true) : _stack.GoBackAsync();

    /// <inheritdoc />
    public UserControl? CurrentView
    {
        get => _currentView;
        set
        {
            if (value?.DataContext is INotifyPropertyChanged model)
            {
                var page = FindOpenView(model);
                if (page != null && page.Ref != value)
                {
                    page.Ref = value;
                }
            }
            if (SetField(ref _currentView, value))
            {
                OnPropertyChanged(nameof(CurrentViewModel));
            }
            OnPropertyChanged(nameof(CanGoBack));
        }
    }
    private UserControl? _currentView;

    /// <inheritdoc />
    public INotifyPropertyChanged? CurrentViewModel => CurrentView?.DataContext as INotifyPropertyChanged;

    internal ViewNavigationWrapper? FindOpenView(INotifyPropertyChanged model) => _stack.FindOpenView(model);
    internal bool IsOpen(ViewNavigationWrapper page) => _stack.IsOpen(page);

    /// <inheritdoc />
    public UserControl? GetViewForViewModel(INotifyPropertyChanged viewModel) =>
        ReferenceEquals(CurrentViewModel, viewModel) ? CurrentView : FindOpenView(viewModel)?.Realize();

    private ViewNavigationWrapper CreatePage(INotifyPropertyChanged model, ViewDefinition definition)
    {
        var page = new ViewNavigationWrapper(this, _closingHandler);
        page.Initialize(model, definition);
        return page;
    }

    /// <inheritdoc />
    public void Show(INotifyPropertyChanged viewModel, ViewDefinition viewDef) =>
        Present(CreatePage(viewModel, viewDef), null);

    /// <inheritdoc />
    public Task ShowDialogAsync(INotifyPropertyChanged viewModel, ViewDefinition viewDef, INotifyPropertyChanged ownerViewModel) =>
        Present(
            CreatePage(viewModel, viewDef),
            FindOpenView(ownerViewModel) ??
            throw new InvalidOperationException("The dialog owner is not open."));

    internal Task Present(ViewNavigationWrapper page, IView? owner) => _stack.Present(page, owner);

    /// <inheritdoc />
    public bool Activate(INotifyPropertyChanged viewModel) => _stack.Activate(viewModel);

    /// <inheritdoc />
    public void Close(INotifyPropertyChanged viewModel)
    {
        FindOpenView(viewModel)?.Close();
    }

    internal Task<bool> RequestCloseAsync(ViewNavigationWrapper page) => _stack.RequestCloseAsync(page);

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    // Notifies observers of a property change.
    // The name of the changed property.
    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new(propertyName));

    // Updates a bound property when its value changes.
    // The field holding the current value.
    // The new value.
    // The name of the changed property.
    // The type of the property.
    // True if the value changed.
    protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}
