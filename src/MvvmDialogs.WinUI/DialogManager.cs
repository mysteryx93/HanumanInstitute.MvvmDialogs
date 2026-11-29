using Windows.ApplicationModel;
using HanumanInstitute.MvvmDialogs.WinUI.Navigation;
using Microsoft.Extensions.Logging;

#if MVVMDIALOGS_UNO
namespace HanumanInstitute.MvvmDialogs.Uno;
#else
namespace HanumanInstitute.MvvmDialogs.WinUI;
#endif

/// <summary>
/// Routes dialog operations to their registered WinUI navigation root.
/// </summary>
public class DialogManager : DialogManagerBase<FrameworkElement>
{
    private readonly DispatcherQueue _dispatcher;
    private readonly List<NavigationRoot> _roots = [];
    private readonly NavigationViewRegistry<NavigationRoot> _views = new();

    /// <summary>
    /// Creates a manager on the WinUI thread or uses the supplied dispatcher.
    /// </summary>
    /// <exception cref="InvalidOperationException">The current thread has no dispatcher and none was supplied.</exception>
    /// <param name="viewLocator">The locator used to resolve views.</param>
    /// <param name="dialogFactory">The factory used to create dialogs.</param>
    /// <param name="logger">The logger used for diagnostic messages.</param>
    /// <param name="dispatcher">The dispatcher used to access the UI thread.</param>
    public DialogManager(IViewLocator? viewLocator = null, IDialogFactory? dialogFactory = null, ILogger<DialogManager>? logger = null, DispatcherQueue? dispatcher = null)
        : base(viewLocator ?? new ViewLocatorBase(), dialogFactory ?? new DialogFactory(), logger)
    {
        _dispatcher = dispatcher ?? DispatcherQueue.GetForCurrentThread() ??
            throw new InvalidOperationException("Create the dialog manager on the WinUI thread or supply its dispatcher.");
    }

    // Opens mapped windows as independent roots and presents other views within a root.
    internal override void ShowResolvedView(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel, ViewDefinition viewDef)
    {
        if (!viewDef.TypeDerivesFrom<Window>())
        {
            base.ShowResolvedView(ownerViewModel, viewModel, viewDef);
            return;
        }

        if (ownerViewModel != null)
        {
            throw new ArgumentException("Open a mapped WinUI window with a null owner.", nameof(ownerViewModel));
        }
        ShowWindow(viewModel, viewDef);
    }

    // Binds and registers the window before activation so its first UI events can use the dialog service.
    private void ShowWindow(INotifyPropertyChanged viewModel, ViewDefinition viewDef)
    {
        var window = (Window)viewDef.Create();
        try
        {
            if (window.Content is not FrameworkElement content)
            {
                throw new InvalidOperationException("A mapped WinUI window must have framework-element content.");
            }
            content.DataContext = viewModel;
            RegisterWindow(window);
            window.Activate();
        }
        catch
        {
            window.Close();
            throw;
        }
    }

    /// <summary>
    /// Registers an independent window with its existing data-bound content on the manager's UI thread.
    /// </summary>
    /// <param name="window">The window to register.</param>
    public void RegisterWindow(Window window)
    {
#if MVVMDIALOGS_UNO
        // Uno can expose distinct queues for windows on the same UI thread.
        bool IsWindowOnDispatcher() => window.DispatcherQueue.HasThreadAccess;
        void Subscribe() => window.Closed += OnWindowDestroyed;
        void Unsubscribe() => window.Closed -= OnWindowDestroyed;
#else
        bool IsWindowOnDispatcher() => window.DispatcherQueue == _dispatcher;
        void Subscribe() => window.AppWindow.Destroying += OnWindowDestroyed;
        void Unsubscribe() => window.AppWindow.Destroying -= OnWindowDestroyed;
#endif

        if (!_dispatcher.HasThreadAccess || !IsWindowOnDispatcher())
        {
            throw new ArgumentException("Register the window on its UI dispatcher.", nameof(window));
        }
        if (_roots.Any(root => ReferenceEquals(root.Window, window)))
        {
            return;
        }
        if (window.Content is not FrameworkElement { DataContext: INotifyPropertyChanged model } content)
        {
            throw new ArgumentException("The root content requires a view model.", nameof(window));
        }
        var root = new NavigationRoot(window, CreateRootView(content, model), _dispatcher);
        _roots.Add(root);
        Subscribe();
        try
        {
            TrackView(root, model, root.RootView);
            root.Attach();
        }
        catch
        {
            Unsubscribe();
            _roots.Remove(root);
            _views.ReleaseRoot(root);
            throw;
        }

        void OnWindowDestroyed(object sender, object args)
        {
            Unsubscribe();
            _roots.Remove(root);
            try
            {
                root.Detach();
            }
            finally
            {
                _views.ReleaseRoot(root);
            }
        }
    }

    /// <summary>
    /// Gets the history of the first registered window that is still open.
    /// </summary>
    public IReadOnlyList<INotifyPropertyChanged> History => _roots.FirstOrDefault()?.History ?? Array.Empty<INotifyPropertyChanged>();

    /// <summary>
    /// Dismisses the default window's popup or goes back one page.
    /// </summary>
    public Task<bool> GoBackAsync() => _roots.FirstOrDefault()?.GoBackAsync() ?? Task.FromResult(false);

    /// <summary>
    /// Dismisses a popup or goes back in the window containing the supplied model.
    /// </summary>
    /// <param name="viewModel">The view model to associate with the view.</param>
    public Task<bool> GoBackAsync(INotifyPropertyChanged viewModel) =>
        GetRoot(FindViewByViewModelOrThrow(viewModel)).GoBackAsync();

    // Resolves an owner to its window. Ownerless requests use registration order.
    internal NavigationRoot GetRoot(IView? owner)
    {
        if (owner == null)
        {
            return _roots.FirstOrDefault() ?? throw new InvalidOperationException("Register a navigation root first.");
        }
        return _views.FindRoot(owner) is { } root && _roots.Contains(root)
            ? root
            : throw new InvalidOperationException("The dialog owner does not belong to an open window.");
    }

        protected override bool IsDesignMode => DesignMode.DesignModeEnabled;

        protected override Task PresentModalViewAsync(IView view, IView owner) =>
        view is ViewWrapper ? base.PresentModalViewAsync(view, owner) : GetRoot(owner).Dialogs.ShowCustomDialogAsync(view, owner);

    /// <inheritdoc />
    public override IDisposable RegisterView(INotifyPropertyChanged viewModel, IView dialog, IView? owner = null) =>
        TrackView(GetRoot(owner), viewModel, dialog);

    // Retain the root through loading, queued presentation and close, including for custom IView implementations.
    private IDisposable TrackView(NavigationRoot root, INotifyPropertyChanged model, IView view) =>
        _views.Register(
            root,
            model,
            view,
            unregister =>
            {
                if (view is ViewWrapper page)
                {
                    page.Root = root;
                    return SubscribeToNavigationEvents(model, page, unregister);
                }
                return SubscribeToViewEvents(model, view, forwardLoadedAndClosed: true, unregister: unregister);
            });

        protected override Task<object?> PresentFrameworkDialogAsync<TSettings>(
        INotifyPropertyChanged? ownerViewModel,
        TSettings settings,
        bool serialize)
    {
        var owner = ownerViewModel == null
            ? null
            : FindViewByViewModel(ownerViewModel) ?? throw new ArgumentException($"No view found with specified ownerViewModel of type {ownerViewModel.GetType()}.");
        var root = GetRoot(owner);
        return root.Dialogs.ShowFrameworkDialogAsync(DialogFactory, owner ?? root.RootView, settings, serialize);
    }

        protected override IView CreateViewWrapper(INotifyPropertyChanged viewModel, ViewDefinition viewDef) => new ViewWrapper(this);

    // Wraps the existing root content without recreating it when returning to the first page.
    private ViewWrapper CreateRootView(FrameworkElement view, INotifyPropertyChanged model)
    {
        var wrapper = new ViewWrapper(this);
        wrapper.Initialize(model, new(view.GetType(), () => view));
        return wrapper;
    }

    /// <inheritdoc />
    public override IView? FindViewByViewModel(INotifyPropertyChanged model) =>
        _views.FindView(model, static view => view is not ViewWrapper page || page.Root.IsOpen(page));

    /// <inheritdoc />
    public override IView? GetMainWindow() => _roots.FirstOrDefault()?.RootView;

        protected override void Dispatch(Action action)
    {
        if (_dispatcher.HasThreadAccess)
        {
            action();
        }
        else if (!_dispatcher.TryEnqueue(() => action()))
        {
            throw DispatcherUnavailable();
        }
    }

        protected override Task<T> DispatchAsync<T>(Func<T> action)
    {
        if (_dispatcher.HasThreadAccess)
        {
            return Task.FromResult(action());
        }

        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!_dispatcher.TryEnqueue(() =>
            {
                try
                {
                    completion.SetResult(action());
                }
                catch (Exception error)
                {
                    completion.SetException(error);
                }
            }))
        {
            completion.SetException(DispatcherUnavailable());
        }
        return completion.Task;
    }

    // Reports that the dispatcher stopped accepting dialog work.
    private static InvalidOperationException DispatcherUnavailable() =>
        new("The WinUI dispatcher is no longer accepting work.");
}
