#pragma warning disable CS1591
#pragma warning disable CS8618
namespace HanumanInstitute.MvvmDialogs.Avalonia.Navigation;

/// <summary>
/// Class wrapping an instance of Avalonia <see cref="UserControl"/> within <see cref="IView"/>.
/// </summary>
/// <seealso cref="IView" />
public class ViewNavigationWrapper : NavigationPage<UserControl>
{
    private readonly INavigationManager _navigation;
    internal ViewClosingHandler? ClosingHandler { get; }

    /// <summary>
    /// Initializes a new instance of the ViewNavigationWrapper class. 
    /// </summary>
    /// <param name="navigationManager">The <see cref="INavigationManager"/> to set.</param>
    /// <param name="closingHandler">A handler for the Closing event. Note that the Closing event is unsupported in this class and we thus support a single listener.</param>
    public ViewNavigationWrapper(INavigationManager navigationManager, ViewClosingHandler? closingHandler)
    {
        _navigation = navigationManager;
        ClosingHandler = closingHandler;
    }

        protected override void Bind(UserControl view, INotifyPropertyChanged model) => view.DataContext = model;

    internal Control? GetOverlayOwner() => IsConfirming ? _navigation.CurrentView : Ref;

    /// <inheritdoc />
    public override object RefObj => Ref ??
                                     (_navigation is NavigationManager manager && manager.IsOpen(this) ? Realize() : null)!;

    internal override bool HasSeparateCloseHandler(NavigationPage<UserControl> page) =>
        ClosingHandler != null && !Equals(ClosingHandler, ((ViewNavigationWrapper)page).ClosingHandler);

    /// <inheritdoc />
    public override async Task ShowDialogAsync(IView owner)
    {
        if (_navigation is NavigationManager manager)
        {
            await manager.Present(this, owner).ConfigureAwait(true);
            return;
        }
        var task = _navigation.ShowDialogAsync(ViewModel, ViewDef, owner.ViewModel!);
        Ref = _navigation.CurrentView!;
        NotifyLoaded();
        await task.ConfigureAwait(true);
    }

    /// <inheritdoc />
    public override void Show(IView? owner)
    {
        if (_navigation is NavigationManager manager)
        {
            manager.Present(this, null);
            return;
        }
        _navigation.Show(ViewModel, ViewDef);
        Ref = _navigation.CurrentView!;
        NotifyLoaded();
    }

    /// <inheritdoc />
    public override void Activate()
    {
        if (!ReferenceEquals(_navigation.CurrentView?.DataContext, ViewModel))
        {
            if (_navigation.Activate(ViewModel) && _navigation is not NavigationManager)
            {
                Ref = _navigation.CurrentView!;
                NotifyLoaded();
            }
        }
    }

        protected override async Task CloseAsync()
    {
        if (_navigation is NavigationManager manager)
        {
            await manager.RequestCloseAsync(this).ConfigureAwait(true);
        }
        else if (await ConfirmAsync().ConfigureAwait(true))
        {
            _navigation.Close(ViewModel);
            NotifyClosed();
        }
    }

        protected override Task<bool> ConfirmCloseAsync() =>
        ClosingConfirmed || ClosingHandler == null ? Task.FromResult(true) : ClosingHandler(this);

    /// <inheritdoc />
    public override bool IsEnabled
    {
        get => Ref?.IsEnabled ?? true;
        set
        {
            if (Ref is { } view)
            {
                view.IsEnabled = value;
            }
        }
    }

    /// <inheritdoc />
    public override bool IsVisible => Ref is { } view && ReferenceEquals(view, _navigation.CurrentView);
}
