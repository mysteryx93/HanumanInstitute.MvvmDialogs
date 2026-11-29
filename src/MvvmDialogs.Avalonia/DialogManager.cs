using System.Runtime.CompilerServices;
using Avalonia.Media;
using Microsoft.Extensions.Logging;

namespace HanumanInstitute.MvvmDialogs.Avalonia;

/// <summary>
/// DialogManager for Avalonia.
/// </summary>
public class DialogManager : DialogManagerBase<ContentControl>
{
    private readonly ConditionalWeakTable<Window, IView> _windows = new();
    private readonly NavigationManager? _navigationManager;
    private readonly IDispatcher _dispatcher;

    /// <inheritdoc />
    public DialogManager(
        IViewLocator? viewLocator = null,
        IDialogFactory? dialogFactory = null,
        ILogger<DialogManager>? logger = null,
        IDispatcher? dispatcher = null,
        Control? customNavigationRoot = null)
        :
        base(viewLocator ?? new ViewLocatorBase(), dialogFactory ?? new DialogFactory(), logger)
    {
        _dispatcher = dispatcher ?? Dispatcher.UIThread;
        if (Application.Current?.ApplicationLifetime is ISingleViewApplicationLifetime ||
            ViewLocator is IViewLocatorNavigation { UseSinglePageNavigation: true })
        {
            _navigationManager = new(ConfirmViewClosingAsync);
            _navigationManager.Launch(customNavigationRoot);
        }
    }

    /// <summary>
    /// If using single-page navigation mode, returns the navigation manager.
    /// </summary>
    public INavigationManager? NavigationManager => _navigationManager;

        protected override bool IsDesignMode => Design.IsDesignMode;

    /// <inheritdoc />
    public override IDisposable RegisterView(INotifyPropertyChanged viewModel, IView dialog, IView? owner = null)
    {
        if (dialog is ViewNavigationWrapper page)
        {
            return SubscribeToNavigationEvents(viewModel, page);
        }
        if (dialog is not ViewWrapper wrapper)
        {
            return base.RegisterView(viewModel, dialog, owner);
        }

        var window = wrapper.Ref;
        _windows.Add(window, dialog);
        return SubscribeToViewEvents(viewModel, dialog, true, Closing, () => _windows.Remove(window));

        async void Closing(object? sender, CancelEventArgs e)
        {
            var reason = (e as WindowClosingEventArgs)?.CloseReason ?? WindowCloseReason.WindowClosing;
            // Avalonia visits children first. The nearest managed owner handles their request.
            if (reason == WindowCloseReason.OwnerWindowClosing &&
                window.Owner is Window ownerWindow && FindManagedWindow(ownerWindow) != null)
            {
                return;
            }

            if (reason is WindowCloseReason.WindowClosing or WindowCloseReason.OwnerWindowClosing)
            {
                await CloseBranchAsync(dialog, e);
            }
            else if (!e.Cancel && !dialog.ClosingConfirmed)
            {
                if (IsClosePending(dialog))
                {
                    e.Cancel = true;
                }
                else
                {
                    View_Closing(dialog, e);
                }
            }
        }
    }

    // Keep one wrapper identity for the lifetime of a managed window.
    private IView? FindManagedWindow(Window window) => _windows.TryGetValue(window, out var view) ? view : null;

    private IView? FindOrWrapWindow(Window? window) =>
        window == null ? null : FindManagedWindow(window) ?? window.AsWrapper();

        protected override IEnumerable<IView>? GetOwnedViews(IView owner)
    {
        var window = (Window)owner.RefObj;
        if (FindManagedWindow(window) != owner)
        {
            return null;
        }
        if (window.ClosingBehavior != WindowClosingBehavior.OwnerAndChildWindows)
        {
            return Array.Empty<IView>();
        }
        return window.OwnedWindows.Select(FindManagedWindow).OfType<IView>();
    }

        protected override IView CreateViewWrapper(INotifyPropertyChanged viewModel, ViewDefinition viewDef)
    {
        var expectedType = _navigationManager != null ? typeof(UserControl) : typeof(Window);
        if (!expectedType.IsAssignableFrom(viewDef.ViewType))
        {
            throw new TypeLoadException(
                $"Dialog view {viewDef.ViewType.FullName} for {viewModel.GetType().FullName} must derive from {expectedType.FullName}.");
        }
        return _navigationManager is { } navigation
            ? new ViewNavigationWrapper(navigation, ConfirmViewClosingAsync)
            : new ViewWrapper();
    }

    private static IEnumerable<Window> Windows =>
        (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Windows ?? Array.Empty<Window>();

    /// <inheritdoc />
    public override IView? FindViewByViewModel(INotifyPropertyChanged viewModel)
    {
        if (_navigationManager is { } navigation)
        {
            return navigation.FindOpenView(viewModel);
        }
        var window = Windows.FirstOrDefault(x => ReferenceEquals(viewModel, x.DataContext));
        return FindOrWrapWindow(window);
    }

    /// <inheritdoc />
    public override IView? GetMainWindow()
    {
        if (_navigationManager != null)
        {
            return null;
        }

        return FindOrWrapWindow((Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow);
    }

    /// <inheritdoc />
    public override IView? GetDummyWindow()
    {
        if (_navigationManager != null)
        {
            return null;
        }

        var parent = new Window
        {
            Height = 1,
            Width = 1,
            WindowDecorations = WindowDecorations.None,
            ShowInTaskbar = false,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Background = Brushes.Transparent
        };
        parent.Show();
        return parent.AsWrapper();
    }

        protected override void Dispatch(Action action)
    {
        if (_dispatcher.CheckAccess())
        {
            action();
        }
        else
        {
            _dispatcher.Post(action, DispatcherPriority.Render);
        }
    }

        protected override Task<T> DispatchAsync<T>(Func<T> action) =>
        _dispatcher.CheckAccess() ? Task.FromResult(action()) : UiExtensions.RunUiAsync(_dispatcher, action, DispatcherPriority.Render);
}
