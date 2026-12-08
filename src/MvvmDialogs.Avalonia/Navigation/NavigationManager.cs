using System.Runtime.CompilerServices;
using Avalonia.Animation;
using Avalonia.Interactivity;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Navigation;

/// <inheritdoc cref="INavigationManager"/>
public class NavigationManager : INotifyPropertyChanged, INavigationManager, IWeakEventSubscriber<EventArgs>
{
    // Keep observing closure after detachment without letting the host retain an abandoned navigation root.
    private static readonly WeakEvent<TopLevel, EventArgs> s_hostClosed = WeakEvent.Register<TopLevel>(
        static (top, handler) => top.Closed += handler,
        static (top, handler) => top.Closed -= handler);

    private readonly NavigationStack<ViewNavigationWrapper, UserControl> _stack;
    // Wrappers and the dialog manager act on the stack directly.
    internal NavigationStack<ViewNavigationWrapper, UserControl> Stack => _stack;
    private readonly ViewClosingHandler? _closingHandler;
    private readonly IPageTransition? _navigationTransition;

    /// <summary>
    /// Gets the window hosting the navigation stack when the root is a window.
    /// </summary>
    internal Window? RootWindow => _root as Window;

    /// <summary>
    /// Gets the registry used to dismiss overlays during back navigation.
    /// </summary>
    public CancellableActions CancellableActions { get; }
    private Control? _root;
    private TopLevel? _top;
    private Window? _confirmingRoot;
    private Window? _approvedRoot;

    /// <summary>
    /// Creates a navigation manager with an optional close handler.
    /// </summary>
    /// <param name="closingHandler">The handler that confirms page close requests.</param>
    /// <param name="cancellableActions">The overlay registry, or null to use the shared registry.</param>
    public NavigationManager(ViewClosingHandler? closingHandler, CancellableActions? cancellableActions = null)
        : this(closingHandler, cancellableActions, null) { }

    /// <summary>
    /// Creates a navigation manager with the animation for its built-in presenter.
    /// </summary>
    internal NavigationManager(ViewClosingHandler? closingHandler, CancellableActions? cancellableActions, IPageTransition? navigationTransition)
    {
        CancellableActions = cancellableActions ?? CancellableActions.Default;
        _closingHandler = closingHandler;
        _navigationTransition = navigationTransition;
        _stack = new(this);
        Navigation.CancellableActions.RegistrationsChanged.Subscribe(CancellableActions, this);
    }

    /// <inheritdoc />
    public IReadOnlyList<INotifyPropertyChanged> History => _stack.History;

    /// <inheritdoc />
    public void Launch(Control? customNavigationRoot = null)
    {
        var lifetime = Application.Current?.ApplicationLifetime;
        if (customNavigationRoot != null && (ReferenceEquals(customNavigationRoot, _root) ||
            (_root is Window currentWindow && ReferenceEquals(currentWindow.Content, customNavigationRoot))))
        {
            return;
        }
        var root = lifetime switch
        {
            IClassicDesktopStyleApplicationLifetime when customNavigationRoot is Window suppliedWindow => suppliedWindow,
            IClassicDesktopStyleApplicationLifetime when customNavigationRoot != null => new NavigationRootWindow { Content = customNavigationRoot },
            IClassicDesktopStyleApplicationLifetime => new NavigationRootWindow(),
            ISingleViewApplicationLifetime => customNavigationRoot ?? new NavigationRoot(),
            _ => customNavigationRoot
        };
        if (ReferenceEquals(root, _root))
        {
            return;
        }
        DetachHost();
        _stack.Transition = GetTransition(root);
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

    // Resolves a supplied transition or configures the built-in page presenter.
    private INavigationTransition? GetTransition(Control? root)
    {
        var content = root is Window window ? window.Content : (root as NavigationRoot)?.Content;
        if (content is INavigationTransition contentTransition && content is not NavigationPresenter)
        {
            return contentTransition;
        }
        if (root is INavigationTransition rootTransition && root is not NavigationPresenter)
        {
            return rootTransition;
        }
        return SetPresenterTransition((content as INavigationHost)?.NavigationPresenter ?? content as NavigationPresenter ??
                                      (root as INavigationHost)?.NavigationPresenter ?? root as NavigationPresenter);
    }

    // Supplies the manager's default when the presenter has no animation of its own.
    private INavigationTransition? SetPresenterTransition(NavigationPresenter? presenter)
    {
        if (presenter == null)
        {
            return null;
        }
        presenter.PageTransition ??= _navigationTransition;
        return presenter.PageTransition != null ? presenter : null;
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
        _stack.Transition = null;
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
        get;
        set
        {
            if (value?.DataContext is INotifyPropertyChanged model)
            {
                var page = _stack.FindOpenView(model);
                if (page != null && page.Ref != value)
                {
                    page.Ref = value;
                }
            }
            if (!EqualityComparer<UserControl?>.Default.Equals(field, value))
            {
                field = value;
                OnPropertyChanged(nameof(CurrentView));
                OnPropertyChanged(nameof(CurrentViewModel));
            }
            OnPropertyChanged(nameof(CanGoBack));
        }
    }

    /// <inheritdoc />
    public INotifyPropertyChanged? CurrentViewModel => CurrentView?.DataContext as INotifyPropertyChanged;

    /// <inheritdoc />
    public UserControl? GetViewForViewModel(INotifyPropertyChanged viewModel) =>
        ReferenceEquals(CurrentViewModel, viewModel) ? CurrentView : _stack.FindOpenView(viewModel)?.Realize();

    // Creates an uninitialized page that confirms closure through this manager's handler.
    internal ViewNavigationWrapper CreateWrapper() => new(this, _closingHandler);

    private ViewNavigationWrapper CreatePage(INotifyPropertyChanged model, ViewDefinition definition)
    {
        var page = CreateWrapper();
        page.Initialize(model, definition);
        return page;
    }

    /// <inheritdoc />
    public void Show(INotifyPropertyChanged viewModel, ViewDefinition viewDef) =>
        _stack.Show(CreatePage(viewModel, viewDef));

    /// <inheritdoc />
    public void Show(ViewNavigationWrapper page, ViewDefinition definition, ShowOptions options) => _stack.Show(page, options);

    /// <inheritdoc />
    public Task ShowAsync(
        ViewNavigationWrapper page, ViewDefinition definition, IView? source,
        ShowOptions options, System.Threading.CancellationToken cancellationToken) =>
        _stack.ShowAsync(page, source, options, cancellationToken);

    /// <inheritdoc />
    public Task ShowDialogAsync(INotifyPropertyChanged viewModel, ViewDefinition viewDef, INotifyPropertyChanged ownerViewModel) =>
        _stack.ShowDialogAsync(
            CreatePage(viewModel, viewDef),
            _stack.FindOpenView(ownerViewModel) ??
            throw new InvalidOperationException("The dialog owner is not open."));

    /// <inheritdoc />
    public bool Activate(INotifyPropertyChanged viewModel) => _stack.Activate(viewModel);

    /// <inheritdoc />
    public void Close(INotifyPropertyChanged viewModel)
    {
        _stack.FindOpenView(viewModel)?.Close();
    }

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Notifies observers of a property change.
    /// </summary>
    /// <param name="propertyName">The name of the changed property.</param>
    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new(propertyName));
}
