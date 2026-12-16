using Avalonia.Animation;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Navigation;

/// <summary>
/// Manages the page navigation of one window, or of a single-view application.
/// It is the data context of the navigation layout, which can bind to CurrentView, History and CanGoBack.
/// </summary>
public class NavigationManager : NavigationManagerBase<ViewNavigationWrapper, UserControl, IPageTransition>, IWeakEventSubscriber<EventArgs>
{
    // Keep observing closure after detachment without letting the window retain an abandoned navigation.
    private static readonly WeakEvent<TopLevel, EventArgs> s_hostClosed = WeakEvent.Register<TopLevel>(
        static (top, handler) => top.Closed += handler,
        static (top, handler) => top.Closed -= handler);

    private Control? _view;
    private TopLevel? _top;

    /// <summary>
    /// Creates the navigation of a window, or of a single-view application, to attach to its view with AttachView.
    /// </summary>
    /// <param name="pageTransition">The default animation of a NavigationPresenter that declares none.</param>
    public NavigationManager(IPageTransition? pageTransition = null)
        : base(pageTransition)
    {
    }

    /// <inheritdoc />
    protected override IPageTransition? DefaultPageTransition =>
        (DialogManager as DialogManager)?.DefaultPageTransition;

    /// <summary>
    /// Gets the window or layout that displays the pages, or null when none is attached.
    /// </summary>
    public Control? View => _view;

    /// <summary>
    /// Gets the window that displays the pages, or null in a single-view application.
    /// </summary>
    public Window? Window => _view as Window;

    /// <summary>
    /// Displays the pages in a window. Attaching another window or layout closes the pages and requests of the previous one.
    /// The window gets this navigation as its data context, and its content is the navigation layout.
    /// </summary>
    /// <param name="window">The window that displays the pages.</param>
    /// <param name="layout">The navigation layout around the pages, or null to use the window's own content,
    /// or to fill an empty window with a NavigationPresenter. The layout contains a NavigationPresenter, is one,
    /// or handles transitions itself through INavigationTransition and displays CurrentView.</param>
    /// <exception cref="ArgumentNullException">The window is null.</exception>
    /// <exception cref="InvalidOperationException">The layout has no NavigationPresenter.</exception>
    public void AttachView(Window window, Control? layout = null)
    {
        if (window == null)
        {
            throw new ArgumentNullException(nameof(window));
        }
        if (IsAttached && ReferenceEquals(window, _view))
        {
            return;
        }
        if (layout != null)
        {
            window.Content = layout;
        }
        window.Content ??= new NavigationPresenter();
        Attach(window);
    }

    /// <summary>
    /// Displays the pages in the layout of a single-view application, or in a window.
    /// Attaching another window or layout closes the pages and requests of the previous one.
    /// The layout gets this navigation as its data context.
    /// </summary>
    /// <param name="layout">The navigation layout. It contains a NavigationPresenter, is one,
    /// or handles transitions itself through INavigationTransition and displays CurrentView.</param>
    /// <exception cref="ArgumentNullException">The layout is null.</exception>
    /// <exception cref="InvalidOperationException">The layout has no NavigationPresenter.</exception>
    public void AttachView(Control layout)
    {
        if (layout == null)
        {
            throw new ArgumentNullException(nameof(layout));
        }
        if (layout is Window window)
        {
            AttachView(window);
        }
        else if (!IsAttached || !ReferenceEquals(layout, _view))
        {
            Attach(layout);
        }
    }

    private void Attach(Control view)
    {
        BeginAttach();
        var transition = GetTransition(view) ?? throw new InvalidOperationException(
            $"The navigation layout {((view as ContentControl)?.Content ?? view).GetType().FullName} must contain a NavigationPresenter.");
        _view = view;
        view.DataContext = this;
        view.AttachedToVisualTree += ViewAttached;
        view.DetachedFromVisualTree += ViewDetached;
        if (view is Window window)
        {
            window.Closing += WindowClosing;
        }
        SetTopLevel(TopLevel.GetTopLevel(view));
        EndAttach(transition);
        SetReady();
    }

    /// <inheritdoc />
    protected override void OnDetaching()
    {
        SetTopLevel(null);
        var view = _view!;
        view.AttachedToVisualTree -= ViewAttached;
        view.DetachedFromVisualTree -= ViewDetached;
        if (view is Window window)
        {
            window.Closing -= WindowClosing;
        }
        if (ReferenceEquals(view.DataContext, this))
        {
            view.DataContext = null;
        }
        _view = null;
    }

    /// <summary>
    /// Resolves the handler of page transitions for a view: its content or the view itself when it implements
    /// INavigationTransition, otherwise its NavigationPresenter, which becomes the Presenter.
    /// </summary>
    /// <param name="view">The window or layout that displays the pages.</param>
    /// <returns>The transition handler, or null when the view has none.</returns>
    protected virtual INavigationTransition? GetTransition(Control view)
    {
        var content = (view as ContentControl)?.Content;
        if (content is INavigationTransition contentTransition && content is not NavigationPresenter)
        {
            return contentTransition;
        }
        if (view is INavigationTransition viewTransition && view is not NavigationPresenter)
        {
            return viewTransition;
        }
        var presenter = FindPresenter(view);
        Presenter = presenter;
        return presenter;
    }

    /// <summary>
    /// Finds the presenter that displays the pages: the view itself, or the first NavigationPresenter in its logical tree.
    /// Override it when the presenter isn't in the logical tree yet, such as one that a control template creates.
    /// </summary>
    /// <param name="view">The window or layout that displays the pages.</param>
    /// <returns>The presenter, or null when the view has none.</returns>
    protected virtual NavigationPresenter? FindPresenter(Control view) =>
        view as NavigationPresenter ?? view.GetLogicalDescendants().OfType<NavigationPresenter>().FirstOrDefault();

    /// <inheritdoc />
    /// <remarks>A layout of a single-view application has no window to close.</remarks>
    protected override bool HasWindow => _view is Window;

    /// <inheritdoc />
    protected override void CloseWindow() => Window?.Close();

    /// <inheritdoc />
    protected override void ActivateWindow() => Window?.Activate();

    // Keep the window open until its pages have approved closure.
    private void WindowClosing(object? sender, WindowClosingEventArgs e)
    {
        if (!e.Cancel)
        {
            e.Cancel = OnWindowClosing();
        }
    }

    private void ViewAttached(object? sender, VisualTreeAttachmentEventArgs e) => SetTopLevel(TopLevel.GetTopLevel(_view));
    private void ViewDetached(object? sender, VisualTreeAttachmentEventArgs e)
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

    void IWeakEventSubscriber<EventArgs>.OnEvent(object? sender, WeakEvent ev, EventArgs e)
    {
        try
        {
            OnWindowClosed();
        }
        catch (Exception error)
        {
            // The core logged the failure; surface it on the UI thread.
            Dispatcher.UIThread.Post(ExceptionDispatchInfo.Capture(error).Throw);
        }
    }

    // Claim Back before the platform event returns. Dismiss popups after dispatch.
    private void BackRequested(object? sender, RoutedEventArgs e)
    {
        if (!e.Handled)
        {
            e.Handled = OnBackInput();
        }
    }

    /// <inheritdoc />
    protected override INotifyPropertyChanged? GetViewModel(UserControl view) => view.DataContext as INotifyPropertyChanged;
}
