namespace HanumanInstitute.MvvmDialogs.Maui.Navigation;

/// <summary>
/// Displays the navigation manager's current page and runs transitions around page changes.
/// The outgoing and incoming pages animate together. Opening a page plays its PageNavigation.Transition,
/// and closing it plays the same animation backward. A page without one uses PageTransition.
/// NullTransition changes pages without animation.
/// </summary>
public partial class NavigationPresenter : ContentView, INavigationPresenter<INavigationPageTransition<VisualElement>>
{
    // Two slots let a transition show the outgoing and incoming pages together.
    private readonly PresenterSlots _slots;

    /// <summary>
    /// Creates a presenter that fills its area with the pages.
    /// </summary>
    public NavigationPresenter()
    {
        // An empty ContentView can intercept taps on the page beneath it.
        var first = new ContentView { InputTransparent = true };
        var second = new ContentView { InputTransparent = true };
        _slots = new(this, first, second);
        Content = new Grid { Children = { first, second } };
    }

    /// <inheritdoc />
    public INavigationPageTransition<VisualElement>? PageTransition
    {
        get => _slots.PageTransition;
        set => _slots.PageTransition = value;
    }

    /// <inheritdoc />
    public void Display(object? view) => _slots.Display(view as View);

    /// <inheritdoc />
    public Task TransitionAsync(NavigationTransitionContext context, CancellationToken cancellationToken) =>
        _slots.TransitionAsync(context, cancellationToken);

    // Displays the pages in two content views and plays page transitions on them.
    private class PresenterSlots(NavigationPresenter presenter, ContentView first, ContentView second)
        : NavigationSlots<ContentView, INavigationPageTransition<VisualElement>>(first, second)
    {
        protected override object? GetContent(ContentView slot) => slot.Content;

        protected override void SetContent(ContentView slot, object? view)
        {
            slot.Content = (View?)view;
            slot.InputTransparent = view == null;
        }

        protected override bool CanAnimate => presenter.Handler != null && presenter.Width > 0 && presenter.Height > 0;

        protected override bool PresentsImmediately(INavigationPageTransition<VisualElement> transition) => transition is NullTransition;

        protected override async Task AnimateAsync(
            INavigationPageTransition<VisualElement> transition, ContentView outgoing, ContentView incoming,
            bool forward, CancellationToken cancellationToken)
        {
            // Forward places the destination above the page it covers. Back uncovers the destination.
            incoming.ZIndex = forward ? 1 : 0;
            outgoing.ZIndex = forward ? 0 : 1;
            incoming.InputTransparent = true;
            outgoing.InputTransparent = true;
            try
            {
                await transition.AnimateAsync(outgoing, incoming, forward, cancellationToken);
            }
            finally
            {
                incoming.ZIndex = 0;
                outgoing.ZIndex = 0;
                incoming.InputTransparent = false;
                outgoing.InputTransparent = false;
            }
        }
    }
}
