using System.Threading;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using VirtualKey = Windows.System.VirtualKey;
using VirtualKeyModifiers = Windows.System.VirtualKeyModifiers;

namespace HanumanInstitute.MvvmDialogs.WinUI.Navigation;

/// <summary>
/// Manages the page navigation, content dialogs and pending requests of one window.
/// It is the data context of the window's navigation layout, which can bind to CurrentViewModel, History and CanGoBack.
/// </summary>
public partial class NavigationManager : NavigationManagerBase<ViewNavigationWrapper, FrameworkElement, INavigationPageTransition<FrameworkElement>>
{
    private ContentDialogPresenter? _popups;
    // Alt+Left and the GoBack key, attached to the window's content so they also work from the layout.
    private readonly List<KeyboardAccelerator> _backAccelerators = [];
    // The window's content: the layout, or the presenter when there is no layout.
    private FrameworkElement? _content;
    // Set on detach when a framework prompt remains open, to dismiss it once the pages close.
    private bool _dismissPrompt;

    /// <summary>
    /// Creates the navigation of a window, to attach to the window with AttachView.
    /// </summary>
    /// <param name="pageTransition">The default animation of a NavigationPresenter that declares none.</param>
    public NavigationManager(INavigationPageTransition<FrameworkElement>? pageTransition = null)
        : base(pageTransition)
    {
        AddBackAccelerator(VirtualKey.GoBack, VirtualKeyModifiers.None);
        AddBackAccelerator(VirtualKey.Left, VirtualKeyModifiers.Menu);
    }

    /// <inheritdoc />
    protected override INavigationPageTransition<FrameworkElement>? DefaultPageTransition =>
        (DialogManager as DialogManager)?.DefaultPageTransition;

    /// <inheritdoc />
    protected override void OnLifetimeStarted(Task ready, CancellationToken lifetime)
    {
        _popups = new(GetXamlRootAsync(ready, lifetime), lifetime, Stack, CancellableActions);
    }

    // Content dialogs open in the XAML root of the presenter, once it joins the visual tree.
    private async Task<XamlRoot> GetXamlRootAsync(Task ready, CancellationToken lifetime)
    {
        await ready.ConfigureAwait(true);
        lifetime.ThrowIfCancellationRequested();
        return ReadySource.XamlRoot!;
    }

    /// <inheritdoc />
    /// <remarks>Content dialogs already wait for the window's XAML root.</remarks>
    protected override bool DialogsWaitForReady => false;

    /// <summary>
    /// Adds a keyboard shortcut that goes back. Call it from a derived constructor: AttachView places the shortcuts on the window's content.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The modifier keys.</param>
    protected void AddBackAccelerator(VirtualKey key, VirtualKeyModifiers modifiers)
    {
        var accelerator = new KeyboardAccelerator { Key = key, Modifiers = modifiers };
        accelerator.Invoked += BackAcceleratorInvoked;
        _backAccelerators.Add(accelerator);
    }

    /// <summary>
    /// Gets the presenter of content dialogs and message boxes in this window.
    /// </summary>
    public ContentDialogPresenter Popups
    {
        get
        {
            // The presenter belongs to the current lifetime, which starts on first use.
            _ = LifetimeToken;
            return _popups!;
        }
    }

    /// <summary>
    /// Gets the window that displays the pages, or null when no window is attached.
    /// </summary>
    public Window? Window { get; private set; }

    /// <summary>
    /// Displays the pages in a window. Attaching another window closes the pages and requests of the previous one.
    /// The window's content is the navigation layout and gets this navigation as its data context.
    /// </summary>
    /// <param name="window">The window that displays the pages.</param>
    /// <param name="layout">The navigation layout around the pages, or null to use the window's own content,
    /// or to fill an empty window with a NavigationPresenter. The layout contains a NavigationPresenter, is one,
    /// or handles transitions itself through INavigationTransition and displays CurrentView.</param>
    /// <exception cref="ArgumentNullException">The window is null.</exception>
    /// <exception cref="InvalidOperationException">The layout has no NavigationPresenter.</exception>
    public void AttachView(Window window, FrameworkElement? layout = null)
    {
        if (window == null)
        {
            throw new ArgumentNullException(nameof(window));
        }
        if (IsAttached && ReferenceEquals(window, Window))
        {
            return;
        }
        BeginAttach();
        if (layout != null)
        {
            window.Content = layout;
        }
        layout = window.Content as FrameworkElement;
        var transition = layout == null ? null : GetTransition(window, layout);
        if (layout != null && transition == null)
        {
            throw new InvalidOperationException($"The navigation layout {layout.GetType().FullName} must contain a NavigationPresenter.");
        }
        var created = layout == null;
        if (created)
        {
            var presenter = new NavigationPresenter();
            Presenter = presenter;
            layout = presenter;
            transition = presenter;
        }
        Window = window;
        _content = layout!;
        EndAttach(transition);
        ReadySource.Loaded += HostLoaded;
        _content.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler(HostPointerPressed), true);
        _content.KeyboardAcceleratorPlacementMode = KeyboardAcceleratorPlacementMode.Hidden;
        foreach (var accelerator in _backAccelerators)
        {
            _content.KeyboardAccelerators.Add(accelerator);
        }
        window.AppWindow.Closing += WindowClosing;
#if !WINDOWS
        window.Closed += WindowDestroyed;
        Windows.UI.Core.SystemNavigationManager.GetForCurrentView().BackRequested += SystemBackRequested;
#else
        window.AppWindow.Destroying += WindowDestroyed;
#endif
        try
        {
            _content.DataContext = this;
            if (created)
            {
                window.Content = _content;
            }
        }
        catch
        {
            DetachView();
            throw;
        }
        // A layout already in the visual tree raises no further Loaded event.
        if (ReadySource.IsLoaded)
        {
            HostLoaded(ReadySource, new RoutedEventArgs());
        }
    }

    /// <summary>
    /// Resolves the handler of page transitions for the window's content: the layout or the window when it implements
    /// INavigationTransition, otherwise its NavigationPresenter, which becomes the Presenter.
    /// </summary>
    /// <param name="window">The window that displays the pages.</param>
    /// <param name="layout">The window's content.</param>
    /// <returns>The transition handler, or null when the layout has none.</returns>
    protected virtual INavigationTransition? GetTransition(Window window, FrameworkElement layout)
    {
        if (layout is INavigationTransition layoutTransition and not NavigationPresenter)
        {
            return layoutTransition;
        }
        if (window is INavigationTransition windowTransition)
        {
            return windowTransition;
        }
        var presenter = FindPresenter(layout);
        Presenter = presenter;
        return presenter;
    }

    /// <summary>
    /// Finds the presenter that displays the pages: the layout itself, or the first NavigationPresenter within it.
    /// The search follows the children and content of panels, borders, user controls and content controls,
    /// which exist before the layout loads, and the visual tree once it has loaded.
    /// Override it when the presenter appears later, such as one that a control template creates.
    /// </summary>
    /// <param name="layout">The window's content.</param>
    /// <returns>The presenter, or null when the layout has none.</returns>
    protected virtual NavigationPresenter? FindPresenter(FrameworkElement layout)
    {
        var visited = new HashSet<DependencyObject>(ReferenceEqualityComparer.Instance);
        var pending = new Queue<DependencyObject>();
        pending.Enqueue(layout);
        // Breadth first, so an outer presenter wins over one in a nested layout.
        while (pending.Count > 0)
        {
            var element = pending.Dequeue();
            if (!visited.Add(element))
            {
                continue;
            }
            if (element is NavigationPresenter presenter)
            {
                return presenter;
            }
            var content = element switch
            {
                UserControl control => control.Content,
                ContentControl control => control.Content as DependencyObject,
                Border border => border.Child,
                Viewbox box => box.Child,
                _ => null
            };
            if (content != null)
            {
                pending.Enqueue(content);
            }
            if (element is Panel panel)
            {
                foreach (var child in panel.Children)
                {
                    pending.Enqueue(child);
                }
            }
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
            {
                pending.Enqueue(VisualTreeHelper.GetChild(element, i));
            }
        }
        return null;
    }

    // The element whose loading makes content dialogs and native prompts available.
    private FrameworkElement ReadySource => (Presenter as FrameworkElement) ?? _content!;

    // The window is gone: its pages close and the dialog manager releases this navigation.
    private void WindowDestroyed(object sender, object args) => OnWindowClosed();

    // A request during startup waits until the presenter joins the visual tree.
    private void HostLoaded(object sender, RoutedEventArgs args)
    {
        if (ReadySource.XamlRoot != null)
        {
            SetReady();
        }
    }

    /// <inheritdoc />
    protected override void OnDetaching()
    {
        var window = Window!;
        window.AppWindow.Closing -= WindowClosing;
#if !WINDOWS
        window.Closed -= WindowDestroyed;
#else
        window.AppWindow.Destroying -= WindowDestroyed;
#endif
        ReadySource.Loaded -= HostLoaded;
        Presenter?.Display(null);
        if (_content != null)
        {
            _content.RemoveHandler(UIElement.PointerPressedEvent, new PointerEventHandler(HostPointerPressed));
            foreach (var accelerator in _backAccelerators)
            {
                _content.KeyboardAccelerators.Remove(accelerator);
            }
            if (ReferenceEquals(_content.DataContext, this))
            {
                _content.ClearValue(FrameworkElement.DataContextProperty);
            }
            _content = null;
        }
#if !WINDOWS
        Windows.UI.Core.SystemNavigationManager.GetForCurrentView().BackRequested -= SystemBackRequested;
#endif
        _dismissPrompt = Popups.IsOpen && CurrentView is not ContentDialog;
        Window = null;
    }

    /// <inheritdoc />
    /// <remarks>Dismisses the framework prompt that remained open.</remarks>
    protected override void OnDetached()
    {
        if (_dismissPrompt)
        {
            _dismissPrompt = false;
            Popups.Dismiss();
        }
    }

    // A deferred title-bar decision must cancel WinUI's initial close before the event returns.
    private void WindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (!args.Cancel)
        {
            args.Cancel = OnWindowClosing();
        }
    }

    /// <inheritdoc />
    protected override void CloseWindow() => Window?.Close();

    /// <inheritdoc />
    protected override void ActivateWindow() => Window?.Activate();

    // Alt+Left and the GoBack key request Back, as in a WinUI Frame.
    private void BackAcceleratorInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (!args.Handled)
        {
            args.Handled = OnBackInput();
        }
    }

    // The mouse back button requests Back, even when a page handled the press.
    private void HostPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (e.GetCurrentPoint(_content).Properties.IsXButton1Pressed && OnBackInput())
        {
            e.Handled = true;
        }
    }

#if !WINDOWS
    // The hardware or browser Back button. Unhandled, the platform leaves the app.
    private void SystemBackRequested(object? sender, Windows.UI.Core.BackRequestedEventArgs e)
    {
        if (!e.Handled)
        {
            e.Handled = OnBackInput();
        }
    }
#endif

    /// <inheritdoc />
    protected override INotifyPropertyChanged? GetViewModel(FrameworkElement view) => view.DataContext as INotifyPropertyChanged;

    /// <inheritdoc />
    /// <remarks>Content dialogs open as popups, so the presenter keeps the page under them.</remarks>
    protected override void OnCurrentViewChanged(FrameworkElement? previous, FrameworkElement? current)
    {
        if (previous is ContentDialog popup && popup != current)
        {
            Popups.PageRemoved(popup);
        }
        if (!LifetimeToken.IsCancellationRequested && current is not ContentDialog)
        {
            Presenter?.Display(current);
        }
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">The page is a ContentDialog, which opens only as a modal.</exception>
    protected override void ValidatePage(ViewNavigationWrapper page)
    {
        if (typeof(ContentDialog).IsAssignableFrom(page.ViewType))
        {
            throw new InvalidOperationException("Open a ContentDialog with ShowDialogAsync.");
        }
    }

    /// <summary>
    /// Shows a modal page, or a mapped content dialog, and waits until it closes.
    /// </summary>
    /// <param name="page">The modal page.</param>
    /// <param name="owner">The owner of the page.</param>
    /// <returns>A task that completes when the page closes.</returns>
    public override Task ShowDialogAsync(ViewNavigationWrapper page, IView owner)
    {
        ThrowIfDetached();
        return typeof(ContentDialog).IsAssignableFrom(page.ViewType) ?
            Popups.ShowPageAsync(page, (ContentDialog)page.Realize(), owner) :
            base.ShowDialogAsync(page, owner);
    }
}
