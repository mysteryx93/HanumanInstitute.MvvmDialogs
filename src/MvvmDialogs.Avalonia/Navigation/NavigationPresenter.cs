using System.Threading;
using Avalonia.Animation;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Navigation;

/// <summary>
/// Displays the navigation manager's current page and runs transitions around page changes.
/// The outgoing and incoming pages animate together. Opening a page plays its PageNavigation.Transition,
/// and closing it plays the same animation backward. A page without one uses PageTransition.
/// NullTransition changes pages without animation.
/// </summary>
public class NavigationPresenter : Border, INavigationPresenter<IPageTransition>
{
    // Two slots let a transition show the outgoing and incoming pages together.
    private readonly PresenterSlots _slots;

    /// <summary>
    /// Creates a presenter that stretches the pages over its area.
    /// </summary>
    public NavigationPresenter()
    {
        ContentControl first = new(), second = new();
        _slots = new(this, first, second);
        ClipToBounds = true;
        Child = new Panel { Children = { first, second } };
    }

    /// <inheritdoc />
    public IPageTransition? PageTransition
    {
        get => _slots.PageTransition;
        set => _slots.PageTransition = value;
    }

    /// <inheritdoc />
    public void Display(object? view) => _slots.Display(view);

    /// <inheritdoc />
    public Task TransitionAsync(NavigationTransitionContext context, CancellationToken cancellationToken) =>
        _slots.TransitionAsync(context, cancellationToken);

    // Displays the pages in two content controls and plays Avalonia page transitions on them.
    private class PresenterSlots(NavigationPresenter presenter, ContentControl first, ContentControl second)
        : NavigationSlots<ContentControl, IPageTransition>(first, second)
    {
        protected override object? GetContent(ContentControl slot) => slot.Content;

        protected override void SetContent(ContentControl slot, object? view) => slot.Content = view;

        protected override bool CanAnimate =>
            presenter.IsAttachedToVisualTree() && presenter.Bounds.Width > 0 && presenter.Bounds.Height > 0;

        protected override bool PresentsImmediately(IPageTransition transition) => transition is NullTransition;

        protected override async Task AnimateAsync(
            IPageTransition transition, ContentControl outgoing, ContentControl incoming, bool forward, CancellationToken cancellationToken)
        {
            var leaving = new Resting(outgoing);
            var entering = new Resting(incoming);
            // Forward places the destination above the page it covers. Back uncovers the destination.
            incoming.SetCurrentValue(ZIndexProperty, forward ? 1 : 0);
            outgoing.SetCurrentValue(ZIndexProperty, forward ? 0 : 1);
            incoming.SetCurrentValue(IsHitTestVisibleProperty, false);
            outgoing.SetCurrentValue(IsHitTestVisibleProperty, false);
            try
            {
                await transition.Start(outgoing, incoming, forward, cancellationToken);
            }
            finally
            {
                // A progress transition clears its own animated state.
                if (transition is IProgressPageTransition progress)
                {
                    progress.Reset(outgoing);
                    progress.Reset(incoming);
                }
                leaving.Restore();
                entering.Restore();
            }
        }
    }

    // Holds the slot values a transition can change.
    private class Resting(ContentControl slot)
    {
        private readonly ITransform? _transform = slot.RenderTransform;
        private readonly double _opacity = slot.Opacity;
        private readonly bool _visible = slot.IsVisible;
        private readonly bool _hitTestVisible = slot.IsHitTestVisible;
        private readonly int _zIndex = slot.ZIndex;

        public void Restore()
        {
            slot.SetCurrentValue(RenderTransformProperty, _transform);
            slot.SetCurrentValue(OpacityProperty, _opacity);
            slot.SetCurrentValue(IsVisibleProperty, _visible);
            slot.SetCurrentValue(IsHitTestVisibleProperty, _hitTestVisible);
            slot.SetCurrentValue(ZIndexProperty, _zIndex);
        }
    }
}
