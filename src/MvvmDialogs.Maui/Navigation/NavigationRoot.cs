namespace HanumanInstitute.MvvmDialogs.Maui.Navigation;

// Presents one managed navigation stack inside a MAUI window.
internal partial class NavigationRoot : INavigationSurface<VisualElement>
{
    private readonly NavigationStack<ViewWrapper, VisualElement> _navigation;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly HostPage _host;
    private VisualElement? _current;

    internal NavigationRoot(Window window, ViewWrapper rootView)
    {
        Window = window;
        RootView = rootView;
        _navigation = new(this);
        Dialogs = new(_ready.Task, _lifetime.Token);
        _host = new HostPage(_navigation);
    }

    internal Window Window { get; }
    internal ViewWrapper RootView { get; }
    // Presents dialogs in this window.
    internal NavigationDialogPresenter Dialogs { get; }

    // Shares the window's cancellation signal with an add-on dialog.
    internal DialogLifetime ObserveLifetime(IView owner) => new(owner, _lifetime.Token);

    internal Page Page => Window.Page is Shell shell ? shell.CurrentPage ?? shell : _host;
    internal IReadOnlyList<INotifyPropertyChanged> History => _navigation.History;

    // Uses a dedicated page for managed views and retains any native Shell as the first entry.
    internal void Attach()
    {
        Window.Created += WindowCreated;
        var original = Window.Page!;
        _host.Title = original.Title;
        _host.FlowDirection = original.FlowDirection;
        if (original is ContentPage contentPage)
        {
            contentPage.Content = null;
        }
        _navigation.Present(RootView, null);
    }

    private void WindowCreated(object? sender, EventArgs args)
    {
        AttachNativeClose();
        _ready.TrySetResult();
    }

    // Cancels queued dialog requests and retires every entry in this window.
    internal void Detach()
    {
        Window.Created -= WindowCreated;
        DetachNativeClose();
        _lifetime.Cancel();
        _ready.TrySetCanceled();
        _navigation.Clear();
    }

    VisualElement? INavigationSurface<VisualElement>.CurrentView
    {
        get => _current;
        set
        {
            _current = value;
            if (value is Shell shell)
            {
                if (!ReferenceEquals(Window.Page, shell))
                {
                    Window.Page = shell;
                }
                _host.Content = null;
            }
            else
            {
                _host.Content = (View?)value;
                if (value != null && !ReferenceEquals(Window.Page, _host))
                {
                    Window.Page = _host;
                }
            }
        }
    }

    internal bool IsOpen(ViewWrapper page) => _navigation.IsOpen(page);
    internal bool IsCurrent(VisualElement view) => ReferenceEquals(_current, view);
    internal Task<bool> GoBackAsync() => _navigation.GoBackAsync();

    internal Task Present(ViewWrapper view, IView? owner)
    {
        _lifetime.Token.ThrowIfCancellationRequested();
        return _navigation.Present(view, owner);
    }

    internal void Activate(ViewWrapper view)
    {
        if (view != RootView && !_navigation.Activate(view.ViewModel))
        {
            return;
        }
        if (OperatingSystem.IsWindows() || OperatingSystem.IsMacCatalyst())
        {
            Application.Current?.ActivateWindow(Window);
        }
    }

    internal async Task CloseAsync(ViewWrapper view)
    {
        if (view != RootView)
        {
            await _navigation.RequestCloseAsync(view);
        }
        else if (await ConfirmWindowCloseAsync())
        {
            CloseWindow();
        }
    }

    // Share the root's decision between dialog service and native close requests.
    private Task<bool> ConfirmWindowCloseAsync() =>
        RootView.IsConfirming || _lifetime.IsCancellationRequested ? Task.FromResult(false) : RootView.ConfirmAsync();

    // Carry approval through the platform close request.
    private void CloseWindow()
    {
        if (_lifetime.IsCancellationRequested)
        {
            return;
        }
        RootView.ClosingConfirmed = true;
        try
        {
            Application.Current?.CloseWindow(Window);
        }
        finally
        {
            RootView.ClosingConfirmed = false;
        }
    }

    partial void AttachNativeClose();
    partial void DetachNativeClose();

    // Takes hardware Back only while there is a previous managed page.
    private class HostPage(NavigationStack<ViewWrapper, VisualElement> stack) : ContentPage
    {
        protected override bool OnBackButtonPressed()
        {
            if (!stack.CanPop)
            {
                return base.OnBackButtonPressed();
            }
            GoBack();
            return true;
        }

        private async void GoBack() => await stack.GoBackAsync();
    }
}
