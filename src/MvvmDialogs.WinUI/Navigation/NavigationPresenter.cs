using System.Threading;
using Microsoft.UI.Xaml.Controls;

namespace HanumanInstitute.MvvmDialogs.WinUI.Navigation;

/// <summary>
/// Displays the navigation manager's current page and runs transitions around page changes.
/// The outgoing and incoming pages animate together. Opening a page plays its PageNavigation.Transition,
/// and closing it plays the same animation backward. A page without one uses PageTransition.
/// NullTransition changes pages without animation.
/// </summary>
public partial class NavigationPresenter : ContentControl, INavigationPresenter<INavigationPageTransition<FrameworkElement>>
{
    private readonly Grid _host = new();
    // Two slots let a transition show the outgoing and incoming pages together.
    private readonly PresenterSlots _slots;

    /// <summary>
    /// Creates a presenter that stretches the pages over its area.
    /// </summary>
    public NavigationPresenter()
    {
        HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VerticalContentAlignment = VerticalAlignment.Stretch;
        IsTabStop = false;
        ContentPresenter first = CreateSlot(), second = CreateSlot();
        _host.Children.Add(first);
        _host.Children.Add(second);
        _slots = new(_host, first, second);
        Content = _host;
    }

    private static ContentPresenter CreateSlot() => new()
    {
        HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalContentAlignment = VerticalAlignment.Stretch
    };

    /// <inheritdoc />
    public INavigationPageTransition<FrameworkElement>? PageTransition
    {
        get => _slots.PageTransition;
        set => _slots.PageTransition = value;
    }

    /// <inheritdoc />
    public void Display(object? view) => _slots.Display(view);

    /// <inheritdoc />
    public Task TransitionAsync(NavigationTransitionContext context, CancellationToken cancellationToken) =>
        _slots.TransitionAsync(context, cancellationToken);

    // Displays the pages in two content presenters and plays page transitions on them.
    private class PresenterSlots(Grid host, ContentPresenter first, ContentPresenter second)
        : NavigationSlots<ContentPresenter, INavigationPageTransition<FrameworkElement>>(first, second)
    {
        protected override object? GetContent(ContentPresenter slot) => slot.Content;

        protected override void SetContent(ContentPresenter slot, object? view) => slot.Content = view;

        protected override bool CanAnimate => host.XamlRoot != null && host.ActualWidth > 0 && host.ActualHeight > 0;

        protected override bool PresentsImmediately(INavigationPageTransition<FrameworkElement> transition) => transition is NullTransition;

        protected override async Task AnimateAsync(
            INavigationPageTransition<FrameworkElement> transition, ContentPresenter outgoing, ContentPresenter incoming,
            bool forward, CancellationToken cancellationToken)
        {
            var hitTestVisible = host.IsHitTestVisible;
            host.IsHitTestVisible = false;
            // Forward places the destination above the page it covers. Back uncovers the destination.
            Canvas.SetZIndex(incoming, forward ? 1 : 0);
            Canvas.SetZIndex(outgoing, forward ? 0 : 1);
            try
            {
                await transition.AnimateAsync(outgoing, incoming, forward, cancellationToken);
            }
            finally
            {
                Canvas.SetZIndex(incoming, 0);
                Canvas.SetZIndex(outgoing, 0);
                host.IsHitTestVisible = hitTestVisible;
            }
        }
    }
}
