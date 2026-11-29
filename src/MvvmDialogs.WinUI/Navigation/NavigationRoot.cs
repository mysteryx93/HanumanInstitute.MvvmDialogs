using System.Threading;
using Microsoft.UI.Xaml.Controls;

namespace HanumanInstitute.MvvmDialogs.WinUI.Navigation;

// Hosts the page stack, content dialogs and pending requests belonging to one WinUI window.
internal class NavigationRoot : INavigationSurface<FrameworkElement>
{
    private readonly NavigationStack<ViewWrapper, FrameworkElement> _navigation;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly TaskCompletionSource<XamlRoot> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly ContentPresenter _host = new()
    {
        HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalContentAlignment = VerticalAlignment.Stretch
    };
    private FrameworkElement? _current;

    // Creates a navigation surface for an application-created window.
    internal NavigationRoot(Window window, ViewWrapper rootView, DispatcherQueue dispatcher)
    {
        Window = window;
        RootView = rootView;
        _navigation = new(this);
        Dialogs = new(Task.CompletedTask, _lifetime.Token);
        Popups = new(dispatcher, _ready.Task, _lifetime.Token, _navigation);
    }

    // Presents dialogs in this window.
    internal NavigationDialogPresenter Dialogs { get; }

    // Presents content dialogs within this window.
    internal ContentDialogPresenter Popups { get; }

    // Gets the window whose lifetime bounds this root.
    internal Window Window { get; }

    // Gets the entry for the application's original content.
    internal ViewWrapper RootView { get; }

    // Installs the permanent presenter and presents the original content as the first page.
    internal void Attach()
    {
        var original = Window.Content;
        _host.Loaded += HostLoaded;
        Window.AppWindow.Closing += RootClosing;
        try
        {
            Window.Content = _host;
            _navigation.Present(RootView, null);
        }
        catch
        {
            Detach();
            _host.Content = null;
            Window.Content = original;
            throw;
        }
    }

    // A request during startup waits until the presenter joins the visual tree.
    private void HostLoaded(object sender, RoutedEventArgs args)
    {
        if (_host.XamlRoot is { } root)
        {
            _ready.TrySetResult(root);
        }
    }

    // Cancels this host's requests, retires its pages, and dismisses its remaining prompt.
    internal void Detach()
    {
        Window.AppWindow.Closing -= RootClosing;
        _host.Loaded -= HostLoaded;
        var hasFrameworkPrompt = Popups.IsOpen && _current is not ContentDialog;
        _lifetime.Cancel();
        _ready.TrySetCanceled();
        try
        {
            _navigation.Clear();
        }
        finally
        {
            if (hasFrameworkPrompt)
            {
                Popups.Dismiss();
            }
        }
    }

    // A deferred title-bar decision must cancel WinUI's initial close before the event returns.
    private async void RootClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (args.Cancel || RootView.ViewModel is not IViewClosing || RootView.ClosingConfirmed)
        {
            return;
        }
        var decision = RootView.ConfirmAsync();
        if (decision.IsCompleted)
        {
            args.Cancel = !decision.GetAwaiter().GetResult();
            return;
        }
        args.Cancel = true;
        if (await decision && !_lifetime.IsCancellationRequested)
        {
            CloseWindow();
        }
    }

    // Do not ask twice when an approved close raises the window's closing event.
    private void CloseWindow()
    {
        RootView.ClosingConfirmed = true;
        try
        {
            Window.Close();
        }
        finally
        {
            RootView.ClosingConfirmed = false;
        }
    }

    // Gets the open pages in navigation order.
    internal IReadOnlyList<INotifyPropertyChanged> History => _navigation.History;

    // Returns to the previous page after close confirmation, or dismisses the active popup.
    internal Task<bool> GoBackAsync() => Popups.Dismiss() ? Task.FromResult(true) : _navigation.GoBackAsync();

    FrameworkElement? INavigationSurface<FrameworkElement>.CurrentView
    {
        get => _current;
        set
        {
            var previous = _current;
            _current = value;
            if (previous is ContentDialog popup && popup != value)
            {
                Popups.PageRemoved(popup);
            }
            if (!_lifetime.IsCancellationRequested && value is not ContentDialog && !ReferenceEquals(_host.Content, value))
            {
                _host.Content = value;
            }
        }
    }

    // Checks whether an entry has joined this navigation stack.
    internal bool IsOpen(ViewWrapper view) => _navigation.IsOpen(view);

    // Checks whether this root is displaying the view.
    internal bool IsCurrent(FrameworkElement? view) => view != null && view == _current;

    // Presents a page or a mapped content dialog in this root.
    internal Task Present(ViewWrapper view, IView? owner)
    {
        _lifetime.Token.ThrowIfCancellationRequested();
        if (typeof(ContentDialog).IsAssignableFrom(view.ViewType))
        {
            if (owner == null)
            {
                throw new InvalidOperationException("Open a ContentDialog with ShowDialogAsync.");
            }
            return Popups.ShowPageAsync(view, (ContentDialog)view.RefObj, owner);
        }
        if (Popups.IsOpen)
        {
            throw new InvalidOperationException("Dismiss the content dialog before navigating.");
        }
        return _navigation.Present(view, owner);
    }

    // Brings the requested page and its window forward.
    internal void Activate(ViewWrapper view)
    {
        if (view == RootView || (!Popups.IsOpen && _navigation.Activate(view.ViewModel)))
        {
            Window.Activate();
        }
    }

    // Requests closure of a page or the root window.
    internal async Task CloseAsync(ViewWrapper view)
    {
        if (ReferenceEquals(view, RootView))
        {
            if ((view.ClosingConfirmed || await view.ConfirmAsync()) && !_lifetime.IsCancellationRequested)
            {
                CloseWindow();
            }
        }
        else
        {
            await _navigation.RequestCloseAsync(view);
        }
    }
}
