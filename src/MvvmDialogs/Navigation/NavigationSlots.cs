namespace HanumanInstitute.MvvmDialogs;

/// <summary>
/// Displays the current page in one of two slots, and animates page changes by showing the outgoing and incoming
/// pages together. Opening a page plays its declared transition, and closing it plays the same transition backward.
/// A page without one uses PageTransition. A platform presenter extends it with its slot and animation types.
/// </summary>
/// <typeparam name="TSlot">The platform container that displays one page.</typeparam>
/// <typeparam name="TTransition">The platform page animation.</typeparam>
public abstract class NavigationSlots<TSlot, TTransition> : INavigationTransition
    where TSlot : class
    where TTransition : class
{
    private readonly TSlot[] _slots;
    private int _active;
    // Set when the presenter displays a view during a transition's handoff.
    private bool _displayed = true;

    /// <summary>
    /// Creates the slots of a presenter.
    /// </summary>
    /// <param name="first">The slot that initially displays the page.</param>
    /// <param name="second">The slot that receives the next page during a transition.</param>
    /// <exception cref="ArgumentNullException">A slot is null.</exception>
    protected NavigationSlots(TSlot first, TSlot second)
    {
        _slots = [first ?? throw new ArgumentNullException(nameof(first)), second ?? throw new ArgumentNullException(nameof(second))];
    }

    /// <summary>
    /// Gets or sets the animation for pages that declare none. Null presents those pages immediately.
    /// </summary>
    public TTransition? PageTransition { get; set; }

    /// <summary>
    /// Gets the slot that displays the current page.
    /// </summary>
    public TSlot ActiveSlot => _slots[_active];

    /// <summary>
    /// Gets the slot that is free, or that displays the outgoing page during a transition.
    /// </summary>
    public TSlot InactiveSlot => _slots[1 - _active];

    /// <summary>
    /// Gets the view displayed by a slot.
    /// </summary>
    /// <param name="slot">The slot.</param>
    /// <returns>The view, or null when the slot is empty.</returns>
    protected abstract object? GetContent(TSlot slot);

    /// <summary>
    /// Sets the view displayed by a slot.
    /// </summary>
    /// <param name="slot">The slot.</param>
    /// <param name="view">The view, or null to empty the slot.</param>
    protected abstract void SetContent(TSlot slot, object? view);

    /// <summary>
    /// Gets whether the presenter is laid out on screen, so that a page change can animate.
    /// </summary>
    protected abstract bool CanAnimate { get; }

    /// <summary>
    /// Animates the outgoing and incoming slots together. Place the incoming slot above the outgoing one when moving forward,
    /// and the outgoing one above when moving back; block input during the animation, and restore both slots before returning.
    /// </summary>
    /// <param name="transition">The animation to play.</param>
    /// <param name="outgoing">The slot that displays the page being left.</param>
    /// <param name="incoming">The slot that displays the page being shown.</param>
    /// <param name="forward">True when opening a page, or false when returning to a previous page.</param>
    /// <param name="cancellationToken">Cancels the animation.</param>
    /// <returns>A task that completes when the animation finishes.</returns>
    protected abstract Task AnimateAsync(TTransition transition, TSlot outgoing, TSlot incoming, bool forward, CancellationToken cancellationToken);

    /// <summary>
    /// Gets whether a transition presents pages without animation, such as the platform's NullTransition.
    /// </summary>
    /// <param name="transition">The transition to check.</param>
    /// <returns>True to present pages immediately.</returns>
    protected virtual bool PresentsImmediately(TTransition transition) => false;

    /// <summary>
    /// Resolves the animation of a page change: the page's declared transition, or else PageTransition.
    /// </summary>
    /// <param name="declared">The transition declared by the page, or null.</param>
    /// <returns>The animation, or null to present immediately.</returns>
    protected virtual TTransition? ResolveTransition(object? declared) =>
        (declared as TTransition ?? PageTransition) is { } transition && !PresentsImmediately(transition) ? transition : null;

    /// <summary>
    /// Shows a view in the active slot. A view still leaving through the other slot becomes active again.
    /// </summary>
    /// <param name="view">The view to show, or null to empty the active slot.</param>
    public void Display(object? view)
    {
        _displayed = true;
        if (view != null && ReferenceEquals(GetContent(InactiveSlot), view))
        {
            SetContent(ActiveSlot, null);
            _active = 1 - _active;
            return;
        }
        if (!ReferenceEquals(GetContent(ActiveSlot), view))
        {
            SetContent(ActiveSlot, view);
        }
    }

    /// <summary>
    /// Presents the destination in the free slot at the handoff, then animates both slots together.
    /// </summary>
    /// <param name="context">The page switch, direction and optional animation.</param>
    /// <param name="cancellationToken">Signals cancellation of the page change or its animation.</param>
    /// <returns>A task that completes after the transition.</returns>
    public async Task TransitionAsync(NavigationTransitionContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var outgoing = ActiveSlot;
        var incoming = InactiveSlot;
        if (GetContent(outgoing) == null || !CanAnimate)
        {
            context.SwitchPage();
            return;
        }

        // The destination fills the free slot so both pages show during the animation.
        _active = 1 - _active;
        _displayed = false;
        try
        {
            context.SwitchPage();
            if (ReferenceEquals(ActiveSlot, incoming) && GetContent(incoming) != null && GetContent(outgoing) != null &&
                ResolveTransition(context.PageAnimation) is { } transition)
            {
                await AnimateAsync(transition, outgoing, incoming, context.IsForward, cancellationToken);
            }
        }
        finally
        {
            EndTransition();
        }
    }

    // Keeps the slot showing the current view and empties the other one.
    // Without a display during the handoff, the outgoing slot still shows the current view.
    private void EndTransition()
    {
        if (!_displayed)
        {
            _active = 1 - _active;
        }
        _displayed = true;
        SetContent(InactiveSlot, null);
    }
}
