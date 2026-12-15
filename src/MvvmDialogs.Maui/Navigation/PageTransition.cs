namespace HanumanInstitute.MvvmDialogs.Maui;

/// <summary>
/// Configures a page fade, horizontal slide, or both on MAUI.
/// The outgoing and incoming pages animate together.
/// </summary>
public class PageTransition : INavigationPageTransition<VisualElement>
{
    private const string AnimationName = "HanumanInstitute.MvvmDialogs.PageTransition";

    /// <summary>
    /// Gets or sets the duration of the transition in milliseconds.
    /// </summary>
    public uint Duration { get; set; } = 200;

    /// <summary>
    /// Gets or sets whether the outgoing page fades out while the incoming page fades in.
    /// </summary>
    public bool Fade { get; set; } = true;

    /// <summary>
    /// Gets or sets the horizontal travel of each page in device independent units.
    /// Forward moves the pages left and Back moves them right. Zero disables sliding.
    /// </summary>
    public double SlideDistance { get; set; }

    /// <inheritdoc />
    public async Task AnimateAsync(VisualElement? from, VisualElement? to, bool forward, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (Duration == 0 || (!Fade && SlideDistance == 0) || (to ?? from) is not { } owner)
        {
            return;
        }

        var outgoing = from == null ? null : new Resting(from);
        var incoming = to == null ? null : new Resting(to);
        // Forward moves both pages left. Back moves them right.
        var travel = SlideDistance * (forward ? -1 : 1);
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var animation = new Animation(Update, 0, 1);
        try
        {
            Update(0);
            animation.Commit(owner, AnimationName, length: Duration, finished: (_, canceled) => completion.TrySetResult(canceled));
            if (await completion.Task.WaitAsync(cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                throw new OperationCanceledException("The page animation was interrupted.");
            }
        }
        finally
        {
            try
            {
                owner.AbortAnimation(AnimationName);
            }
            finally
            {
                outgoing?.Restore();
                incoming?.Restore();
            }
        }

        // The outgoing page leaves its resting state while the incoming page reaches its own.
        void Update(double progress)
        {
            outgoing?.Apply(this, 1 - progress, travel * progress);
            incoming?.Apply(this, progress, -travel * (1 - progress));
        }
    }

    // Holds a visual's resting values so each frame is computed from them and restored afterward.
    private class Resting(VisualElement visual)
    {
        private readonly double _opacity = visual.Opacity;
        private readonly double _translation = visual.TranslationX;

        public void Apply(PageTransition transition, double visibility, double offset)
        {
            if (transition.Fade)
            {
                visual.Opacity = _opacity * visibility;
            }
            if (transition.SlideDistance != 0)
            {
                visual.TranslationX = _translation + offset;
            }
        }

        public void Restore()
        {
            visual.Opacity = _opacity;
            visual.TranslationX = _translation;
        }
    }
}
