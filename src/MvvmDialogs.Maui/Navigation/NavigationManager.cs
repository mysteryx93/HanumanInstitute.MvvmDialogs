namespace HanumanInstitute.MvvmDialogs.Maui.Navigation;

/// <summary>
/// Manages the page navigation of one MAUI window.
/// It is the binding context of the window and of its navigation layout, which can bind to CurrentViewModel, History and CanGoBack.
/// </summary>
public partial class NavigationManager : NavigationManagerBase<ViewNavigationWrapper, VisualElement, INavigationPageTransition<VisualElement>>
{
    // Replaced on detach, so the previous window keeps its own page.
    private HostPage _host;
    // Fills the host page when the window has no layout.
    private readonly NavigationPresenter _defaultPresenter = new();

    /// <summary>
    /// Creates the navigation of a window, to attach to the window with AttachView.
    /// </summary>
    /// <param name="pageTransition">The default animation of a NavigationPresenter that declares none.</param>
    public NavigationManager(INavigationPageTransition<VisualElement>? pageTransition = null)
        : base(pageTransition)
    {
        _host = new HostPage(this);
    }

    /// <inheritdoc />
    protected override INavigationPageTransition<VisualElement>? DefaultPageTransition =>
        (DialogManager as DialogManager)?.DefaultPageTransition;

    /// <summary>
    /// Gets the window that displays the pages, or null when no window is attached.
    /// </summary>
    public Window? Window { get; private set; }

    /// <summary>
    /// Gets the MAUI page that hosts the managed pages. Each attachment uses a new page.
    /// </summary>
    public Page Page => _host;

    /// <summary>
    /// Displays the pages in a dedicated page of the window.
    /// The window gets this navigation as its binding context. Attaching another window closes the pages and requests of the previous one.
    /// </summary>
    /// <param name="window">The window that displays the pages. When it already shows a ContentPage, as a custom navigation window
    /// declares in XAML, that page's content becomes the layout, and its title and flow direction carry over.</param>
    /// <param name="layout">The navigation layout around the managed pages, or null to use the window's own or fill the window with the pages.
    /// It gets this navigation as its binding context, and contains a NavigationPresenter, is one,
    /// or handles transitions itself through INavigationTransition and displays CurrentView.</param>
    /// <exception cref="ArgumentNullException">The window is null.</exception>
    /// <exception cref="InvalidOperationException">The layout has no NavigationPresenter.</exception>
    public void AttachView(Window window, View? layout = null)
    {
        if (window == null)
        {
            throw new ArgumentNullException(nameof(window));
        }
        if (IsAttached && ReferenceEquals(window, Window))
        {
            return;
        }
        var original = window.Page is { } current && !ReferenceEquals(current, _host) ? current : null;
        // Without a layout, the window's own page content becomes the layout.
        var page = layout == null ? original as ContentPage : null;
        layout ??= page?.Content;
        BeginAttach();
        var transition = layout == null ? null : GetTransition(layout);
        if (layout != null && transition == null)
        {
            throw new InvalidOperationException($"The navigation layout {layout.GetType().FullName} must contain a NavigationPresenter.");
        }
        if (original != null)
        {
            _host.Title = original.Title;
            _host.FlowDirection = original.FlowDirection;
        }
        if (page != null)
        {
            page.Content = null;
        }
        if (layout == null)
        {
            Presenter = _defaultPresenter;
            transition = _defaultPresenter;
            layout = _defaultPresenter;
        }
        else
        {
            layout.BindingContext = this;
        }
        Window = window;
        window.BindingContext = this;
        _host.Content = layout;
        window.Page = _host;
        window.Created += WindowCreated;
        window.Destroying += WindowDestroying;
        EndAttach(transition);
        // A window that MAUI already created raises no further Created event.
        if (window.Handler != null)
        {
            WindowCreated(window, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Resolves the handler of page transitions within a layout: the layout when it implements INavigationTransition,
    /// otherwise its NavigationPresenter, which becomes the Presenter.
    /// </summary>
    /// <param name="layout">The navigation layout.</param>
    /// <returns>The transition handler, or null when the layout has none.</returns>
    protected virtual INavigationTransition? GetTransition(View layout)
    {
        if (layout is INavigationTransition layoutTransition and not NavigationPresenter)
        {
            return layoutTransition;
        }
        var presenter = FindPresenter(layout);
        Presenter = presenter;
        return presenter;
    }

    /// <summary>
    /// Finds the presenter that displays the pages: the layout itself, or the first NavigationPresenter among its descendants.
    /// Override it when the presenter appears later, such as one that a control template creates.
    /// </summary>
    /// <param name="layout">The navigation layout.</param>
    /// <returns>The presenter, or null when the layout has none.</returns>
    protected virtual NavigationPresenter? FindPresenter(View layout) =>
        layout as NavigationPresenter ?? layout.GetVisualTreeDescendants().OfType<NavigationPresenter>().FirstOrDefault();

    private void WindowCreated(object? sender, EventArgs args)
    {
        AttachNativeClose();
        SetReady();
    }

    // The window is gone: its pages close and the dialog manager releases this navigation.
    private void WindowDestroying(object? sender, EventArgs args) => OnWindowClosed();

    /// <inheritdoc />
    protected override void OnDetaching()
    {
        var window = Window!;
        window.Created -= WindowCreated;
        window.Destroying -= WindowDestroying;
        DetachNativeClose();
        // Release the layout and leave the previous window its page, which can't join another window.
        _host.Detach();
        _host = new HostPage(this);
        if (ReferenceEquals(window.BindingContext, this))
        {
            window.BindingContext = null;
        }
        Window = null;
    }

    /// <inheritdoc />
    protected override INotifyPropertyChanged? GetViewModel(VisualElement view) => view.BindingContext as INotifyPropertyChanged;

    /// <inheritdoc />
    /// <remarks>On desktop, the window comes forward.</remarks>
    protected override void ActivateWindow()
    {
        if ((OperatingSystem.IsWindows() || OperatingSystem.IsMacCatalyst()) && Window != null)
        {
            Application.Current?.ActivateWindow(Window);
        }
    }

    /// <inheritdoc />
    protected override void CloseWindow()
    {
        if (Window != null)
        {
            Application.Current?.CloseWindow(Window);
        }
    }

    partial void AttachNativeClose();
    partial void DetachNativeClose();

    // Takes hardware Back while there is a previous managed page, also during a page animation,
    // so the platform does not leave the app.
    private partial class HostPage(NavigationManager navigation) : ContentPage
    {
        private NavigationManager? _navigation = navigation;

        public void Detach()
        {
            var layout = Content;
            Content = null;
            if (layout != null && ReferenceEquals(layout.BindingContext, _navigation))
            {
                layout.ClearValue(BindingContextProperty);
            }
            _navigation = null;
        }

        protected override bool OnBackButtonPressed() => _navigation?.OnBackInput() == true || base.OnBackButtonPressed();
    }
}
