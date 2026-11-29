using HanumanInstitute.MvvmDialogs.Maui.Navigation;
using Microsoft.Extensions.Logging;

namespace HanumanInstitute.MvvmDialogs.Maui;

/// <summary>
/// Routes dialogs and navigation to their registered MAUI window.
/// </summary>
public class DialogManager : DialogManagerBase<VisualElement>
{
    private readonly IDispatcher _dispatcher;
    private readonly List<NavigationRoot> _roots = [];
    private readonly NavigationViewRegistry<NavigationRoot> _views = new();

    /// <summary>
    /// Creates a manager on the MAUI dispatcher or uses the supplied dispatcher.
    /// </summary>
    /// <param name="viewLocator">The locator used to resolve views.</param>
    /// <param name="dialogFactory">The factory used to create dialogs.</param>
    /// <param name="logger">The logger used for diagnostic messages.</param>
    /// <param name="dispatcher">The dispatcher used to access the UI thread.</param>
    public DialogManager(IViewLocator? viewLocator = null, IDialogFactory? dialogFactory = null, ILogger<DialogManager>? logger = null, IDispatcher? dispatcher = null)
        : base(viewLocator ?? new ViewLocatorBase(), dialogFactory ?? new DialogFactory(), logger)
    {
        _dispatcher = dispatcher ?? Dispatcher.GetForCurrentThread() ??
            throw new InvalidOperationException("Create the dialog manager on the MAUI UI thread or supply its dispatcher.");
    }

    /// <summary>
    /// Creates a window to return from the application's CreateWindow override.
    /// The mapping can be a MAUI view or a window containing a ContentPage or Shell.
    /// </summary>
    /// <param name="viewModel">The view model to associate with the view.</param>
    public Window CreateWindow(INotifyPropertyChanged viewModel)
    {
        if (_dispatcher.IsDispatchRequired)
        {
            throw new InvalidOperationException("Create the window on the MAUI UI thread.");
        }
        return CreateRoot(viewModel, ViewLocator.Locate(viewModel)).Window;
    }

    // Opens mapped windows as independent roots; other views stay in the owner's navigation stack.
    internal override void ShowResolvedView(INotifyPropertyChanged? ownerViewModel, INotifyPropertyChanged viewModel, ViewDefinition viewDef)
    {
        if (!viewDef.TypeDerivesFrom<Window>())
        {
            base.ShowResolvedView(ownerViewModel, viewModel, viewDef);
            return;
        }

        if (ownerViewModel != null)
        {
            throw new ArgumentException("Open a mapped window with a null owner.", nameof(ownerViewModel));
        }
        var app = Application.Current ?? throw new InvalidOperationException("No MAUI application is active.");
        var root = CreateRoot(viewModel, viewDef);
        try
        {
            app.OpenWindow(root.Window);
        }
        catch
        {
            DetachRoot(root);
            throw;
        }
    }

    // Converts the original content to the first managed entry before the platform opens the window.
    private NavigationRoot CreateRoot(INotifyPropertyChanged viewModel, ViewDefinition definition)
    {
        if (_roots.Any(root => ReferenceEquals(root.RootView.ViewModel, viewModel)))
        {
            throw new InvalidOperationException("This view model already owns an open window.");
        }

        var mappedView = definition.Create();
        var window = mappedView switch
        {
            Window mapped => mapped,
            View contentView => new Window(
                new ContentPage
                {
                    Content = contentView
                }),
            _ => throw new TypeLoadException("A MAUI root mapping must create a View or a Window.")
        };
        var content = window.Page switch
        {
            Shell shell => (VisualElement)shell,
            ContentPage { Content: View rootContent } => rootContent,
            _ => throw new InvalidOperationException("A mapped window must contain a Shell or a ContentPage with content.")
        };

        var view = new ViewWrapper(this);
        view.Initialize(viewModel, mappedView is View ? definition : new ViewDefinition(content.GetType(), () => content));
        view.Ref = content;
        var root = new NavigationRoot(window, view);
        _roots.Add(root);
        window.Destroying += WindowDestroying;
        try
        {
            TrackView(root, viewModel, view);
            root.Attach();
            return root;
        }
        catch
        {
            DetachRoot(root);
            throw;
        }
    }

    private void WindowDestroying(object? sender, EventArgs args)
    {
        if (_roots.Find(root => ReferenceEquals(root.Window, sender)) is { } found)
        {
            DetachRoot(found);
        }
    }

    // Clears the window and its tracked views, including queued custom views.
    private void DetachRoot(NavigationRoot root)
    {
        if (!_roots.Remove(root))
        {
            return;
        }
        root.Window.Destroying -= WindowDestroying;
        try
        {
            root.Detach();
        }
        finally
        {
            _views.ReleaseRoot(root);
        }
    }

    /// <summary>
    /// Gets the navigation history of the first open window.
    /// </summary>
    public IReadOnlyList<INotifyPropertyChanged> History => _roots.FirstOrDefault()?.History ?? [];

    /// <summary>
    /// Requests Back in the supplied model's window or the first open window.
    /// </summary>
    /// <param name="viewModel">The view model to associate with the view.</param>
    public async Task<bool> GoBackAsync(INotifyPropertyChanged? viewModel = null) =>
        await await DispatchAsync(() => GetRoot(FindViewByViewModelOrThrow(viewModel)).GoBackAsync());

        protected override bool IsDesignMode => DesignMode.IsDesignModeEnabled;

    /// <inheritdoc />
    public override IView? FindViewByViewModel(INotifyPropertyChanged viewModel) =>
        _views.FindView(viewModel, static view => view is not ViewWrapper page || page.Root.IsOpen(page));

    /// <inheritdoc />
    public override IView? GetMainWindow() => _roots.FirstOrDefault()?.RootView;

    /// <inheritdoc />
    public override IDisposable RegisterView(INotifyPropertyChanged viewModel, IView dialog, IView? owner = null) =>
        TrackView(GetRoot(owner), viewModel, dialog);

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

    // Resolves the registered window before awaiting anything.
    internal NavigationRoot GetRoot(IView? owner) =>
        owner == null ? _roots.FirstOrDefault() ?? throw new InvalidOperationException("Create a MAUI window with the dialog manager first.") :
        _views.FindRoot(owner) is { } root && _roots.Contains(root) ? root :
        throw new InvalidOperationException("The owner does not belong to an open window.");

        protected override Task PresentModalViewAsync(IView view, IView owner) =>
        view is ViewWrapper ? base.PresentModalViewAsync(view, owner) : GetRoot(owner).Dialogs.ShowCustomDialogAsync(view, owner);

        protected override Task<object?> PresentFrameworkDialogAsync<TSettings>(
        INotifyPropertyChanged? ownerViewModel,
        TSettings settings,
        bool serialize)
    {
        var owner = FindViewByViewModelOrThrow(ownerViewModel);
        var root = GetRoot(owner);
        return root.Dialogs.ShowFrameworkDialogAsync(DialogFactory, owner ?? root.RootView, settings, serialize);
    }

        protected override IView CreateViewWrapper(INotifyPropertyChanged viewModel, ViewDefinition viewDef)
    {
        if (!viewDef.TypeDerivesFrom<View>())
        {
            throw new TypeLoadException("A MAUI dialog must derive from View or implement IView.");
        }

        return new ViewWrapper(this);
    }

        protected override void Dispatch(Action action)
    {
        if (!_dispatcher.IsDispatchRequired)
        {
            action();
        }
        else if (!_dispatcher.Dispatch(action))
        {
            throw new InvalidOperationException("The MAUI dispatcher is no longer accepting work.");
        }
    }

        protected override Task<T> DispatchAsync<T>(Func<T> action)
    {
        if (!_dispatcher.IsDispatchRequired)
        {
            return Task.FromResult(action());
        }

        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        Dispatch(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        });
        return completion.Task;
    }
}
