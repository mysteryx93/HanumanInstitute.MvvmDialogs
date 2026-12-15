#if NET6_0_OR_GREATER
namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Base of a dialog manager that presents pages in the navigation of each window. It tracks the windows and the views
/// registered in each, opens windows, and routes pages and dialogs to their owner's window. A platform extends it to
/// create, show and watch its windows.
/// </summary>
/// <typeparam name="TView">The platform view type that the dialog manager wraps.</typeparam>
/// <typeparam name="TPage">The platform page wrapper.</typeparam>
/// <typeparam name="TNavigation">The platform navigation of one window.</typeparam>
public abstract class DialogManagerBase<TView, TPage, TNavigation> : DialogManagerBase<TView>
    where TPage : class, INavigationPage<TNavigation>
    where TNavigation : class, INavigationManager<TPage>
{
    private readonly List<TNavigation> _navigations = [];
    private readonly NavigationViewRegistry<TNavigation> _views = new();

    /// <summary>
    /// Initializes the dialog manager.
    /// </summary>
    /// <param name="viewLocator">Locates the views of view models.</param>
    /// <param name="dialogFactory">Shows framework dialogs.</param>
    /// <param name="logger">Receives dialog log messages.</param>
    protected DialogManagerBase(IViewLocator viewLocator, IDialogFactory dialogFactory, ILogger<DialogManagerBase<TView>>? logger)
        : base(viewLocator, dialogFactory, logger)
    {
    }

    /// <summary>
    /// Gets whether views open as pages in window navigation. A platform with another display mode returns false in that mode,
    /// and the members of this class defer to the base dialog manager.
    /// </summary>
    public virtual bool UsesNavigation => true;

    /// <summary>
    /// Gets whether this platform can open windows.
    /// </summary>
    public abstract bool OpensWindows { get; }

    /// <summary>
    /// Gets the navigation of each open window, oldest first. The first is the main window.
    /// </summary>
    public IReadOnlyList<TNavigation> Navigations => _navigations;

    /// <summary>
    /// Creates the navigation of a new window. Override it to supply a NavigationManager subclass.
    /// </summary>
    /// <returns>The new navigation.</returns>
    protected abstract TNavigation CreateNavigation();

    /// <summary>
    /// Creates a navigation and tracks it until its window closes.
    /// </summary>
    /// <returns>The new navigation.</returns>
    protected TNavigation AddNavigation()
    {
        var navigation = CreateNavigation();
        _navigations.Add(navigation);
        navigation.WindowClosed += (_, _) => ReleaseNavigation(navigation);
        return navigation;
    }

    /// <summary>
    /// Releases a window's navigation, closes its pages, and releases its tracked views. The navigation's WindowClosed event calls it.
    /// </summary>
    /// <param name="navigation">The navigation of the window.</param>
    protected void ReleaseNavigation(TNavigation navigation)
    {
        if (!_navigations.Remove(navigation))
        {
            return;
        }
        try
        {
            navigation.DetachView();
        }
        finally
        {
            _views.ReleaseNavigation(navigation);
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// When OpensWindow allows it, a page opens a new window, which completes when the window is ready.
    /// Other pages present in their owner's window, or without an owner in the main window.
    /// </remarks>
    protected override async Task ShowViewAsync(
        IView? owner, INotifyPropertyChanged viewModel, ViewDefinition definition,
        NavigationAction history, CancellationToken token)
    {
        if (!UsesNavigation || !OpensWindow(owner, history) || !definition.TypeDerivesFrom<TView>() || definition.TypeDerivesFrom<IView>())
        {
            await base.ShowViewAsync(owner, viewModel, definition, history, token).ConfigureAwait(true);
            return;
        }
        token.ThrowIfCancellationRequested();
        await OpenWindow(viewModel, definition).Ready.ConfigureAwait(true);
    }

    /// <summary>
    /// Gets whether the first ownerless page opens the main window. By default, only where the platform opens windows.
    /// </summary>
    protected virtual bool OpensFirstWindow => OpensWindows;

    /// <summary>
    /// Decides whether a page opens a new window: NewWindow where the platform opens windows, or the first ownerless page where OpensFirstWindow allows it.
    /// </summary>
    /// <param name="owner">The page's owner, or null.</param>
    /// <param name="history">How the page changes Back history.</param>
    /// <returns>True to open a window.</returns>
    protected virtual bool OpensWindow(IView? owner, NavigationAction history) =>
        history == NavigationAction.NewWindow ? OpensWindows : owner == null && _navigations.Count == 0 && OpensFirstWindow;

    /// <summary>
    /// Opens a window whose navigation starts with the view model's page. The window contains the layout,
    /// or its own content, or the pages directly.
    /// </summary>
    /// <param name="viewModel">The view model of the first page.</param>
    /// <param name="definition">The page's view definition.</param>
    /// <returns>The window's navigation.</returns>
    protected virtual TNavigation OpenWindow(INotifyPropertyChanged viewModel, ViewDefinition definition) =>
        BuildWindow(viewModel, definition, show: true);

    /// <summary>
    /// Creates a window whose navigation starts with the view model's page, and shows it on request.
    /// A failure closes the window and releases its navigation.
    /// </summary>
    /// <param name="viewModel">The view model of the first page.</param>
    /// <param name="definition">The page's view definition.</param>
    /// <param name="show">Whether to show the window.</param>
    /// <returns>The window's navigation.</returns>
    protected TNavigation BuildWindow(INotifyPropertyChanged viewModel, ViewDefinition definition, bool show)
    {
        var page = CreateDialog(viewModel, definition) as TPage ??
                   throw new TypeLoadException($"The first page of a window must be a page view, not a custom view: {definition.ViewType.FullName}.");
        var navigation = AddNavigation();
        Action? closeWindow = null;
        try
        {
            // Register before the window shows so its first UI events can use the dialog service.
            TrackView(navigation, viewModel, page);
            closeWindow = AttachWindow(navigation);
            navigation.Show(page, NavigationAction.Push);
            if (show)
            {
                ShowWindow(navigation);
            }
            return navigation;
        }
        catch
        {
            try
            {
                ReleaseNavigation(navigation);
            }
            finally
            {
                closeWindow?.Invoke();
            }
            throw;
        }
    }

    /// <summary>
    /// Creates a window with its layout and attaches the navigation to it. The navigation reports the window's closure through WindowClosed.
    /// </summary>
    /// <param name="navigation">The window's navigation.</param>
    /// <returns>An action that closes the window when opening fails.</returns>
    protected abstract Action AttachWindow(TNavigation navigation);

    /// <summary>
    /// Shows or activates the window of a navigation once its first page is shown.
    /// </summary>
    /// <param name="navigation">The window's navigation.</param>
    protected abstract void ShowWindow(TNavigation navigation);

    /// <summary>
    /// Finds the navigation of an owner's window. Ownerless requests use the main window, the oldest open one.
    /// </summary>
    /// <param name="owner">The owner, or null.</param>
    /// <returns>The navigation of the owner's window.</returns>
    /// <exception cref="InvalidOperationException">The requested window is unavailable.</exception>
    public TNavigation FindNavigation(IView? owner)
    {
        if (owner == null)
        {
            return _navigations.FirstOrDefault() ??
                   throw new InvalidOperationException("No window is open. Open the first window through the dialog manager.");
        }
        return FindViewNavigation(owner) ?? throw new InvalidOperationException("The owner does not belong to an open window.");
    }

    /// <inheritdoc />
    public override INavigationHistory? GetNavigation(INotifyPropertyChanged ownerViewModel) =>
        FindViewByViewModel(ownerViewModel) is { } view && FindViewNavigation(view) is { } navigation ? navigation : null;

    // Finds the open navigation of a page or registered view.
    private TNavigation? FindViewNavigation(IView view)
    {
        var navigation = (view as TPage)?.Navigation ?? _views.FindNavigation(view);
        return navigation != null && _navigations.Contains(navigation) ? navigation : null;
    }

    /// <inheritdoc />
    /// <remarks>Finds an open page in any window, or else a registered custom view.</remarks>
    public override IView? FindViewByViewModel(INotifyPropertyChanged viewModel) =>
        _navigations.Select(x => x.FindOpenView(viewModel)).FirstOrDefault(x => x != null) ??
        _views.FindView(viewModel, static x => x is not TPage);

    /// <inheritdoc />
    /// <remarks>Returns the current page of the main window, which owns ownerless framework dialogs.</remarks>
    public override IView? GetMainWindow() => _navigations.FirstOrDefault()?.CurrentPage;

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">The view model is registered in another window.</exception>
    public override IDisposable RegisterView(INotifyPropertyChanged viewModel, IView dialog, IView? owner = null)
    {
        if (!UsesNavigation)
        {
            return base.RegisterView(viewModel, dialog, owner);
        }
        // A page bound to a navigation before registration stays in it.
        var navigation = (dialog as TPage)?.Navigation ?? FindNavigation(owner);
        return TrackView(navigation, viewModel, dialog);
    }

    /// <summary>
    /// Registers a view in a window's navigation. The registration retains the window through loading, queued presentation and close,
    /// including for custom IView implementations. A view model has one view: lookups, Activate, Close and lifecycle events
    /// would not know which window to use.
    /// </summary>
    /// <param name="navigation">The navigation of the view's window.</param>
    /// <param name="viewModel">The view model of the view.</param>
    /// <param name="view">The view to register.</param>
    /// <returns>A registration that releases the view when disposed.</returns>
    /// <exception cref="InvalidOperationException">The view model is registered in another window.</exception>
    protected IDisposable TrackView(TNavigation navigation, INotifyPropertyChanged viewModel, IView view) =>
        _views.Register(
            navigation,
            viewModel,
            view,
            unregister =>
            {
                if (view is TPage page)
                {
                    page.Navigation = navigation;
                    // Pages raise their lifecycle callbacks as they enter and leave the history.
                    return SubscribeToNavigationEvents(viewModel, page, unregister);
                }
                return SubscribeToViewEvents(viewModel, view, forwardLoadedAndClosed: true, unregister: unregister);
            });

    /// <inheritdoc />
    /// <remarks>A custom view presents within its owner's window lifetime.</remarks>
    protected override Task PresentModalViewAsync(IView view, IView owner) =>
        !UsesNavigation || view is TPage ? base.PresentModalViewAsync(view, owner) : FindNavigation(owner).Dialogs.ShowCustomDialogAsync(view, owner);

    /// <inheritdoc />
    /// <remarks>Framework dialogs present in their owner's window, one at a time per window unless concurrent dialogs are allowed.
    /// Ownerless dialogs belong to the current page of the main window.</remarks>
    protected override Task<object?> PresentFrameworkDialogAsync<TSettings>(INotifyPropertyChanged? ownerViewModel, TSettings settings, bool serialize)
    {
        if (!UsesNavigation)
        {
            return base.PresentFrameworkDialogAsync(ownerViewModel, settings, serialize);
        }
        var owner = ownerViewModel == null
            ? null
            : FindViewByViewModel(ownerViewModel) ?? throw new ArgumentException($"No view found with specified ownerViewModel of type {ownerViewModel.GetType()}.");
        var navigation = FindNavigation(owner);
        owner ??= navigation.CurrentPage ?? throw new InvalidOperationException("The main window has no page.");
        return navigation.Dialogs.ShowFrameworkDialogAsync(DialogFactory, owner, settings, serialize);
    }
}
#endif
