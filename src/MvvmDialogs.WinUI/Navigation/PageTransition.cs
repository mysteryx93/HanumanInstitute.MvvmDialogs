using System.Threading;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;

namespace HanumanInstitute.MvvmDialogs.WinUI;

/// <summary>
/// Configures a page fade, horizontal slide, or both on WinUI and Uno.
/// The outgoing and incoming pages animate together.
/// </summary>
public class PageTransition : INavigationPageTransition<FrameworkElement>
{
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
    public async Task AnimateAsync(FrameworkElement? from, FrameworkElement? to, bool forward, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (Duration == 0 || (!Fade && SlideDistance == 0) || (from == null && to == null))
        {
            return;
        }

        var storyboard = new Storyboard();
        var restore = new List<Action>();
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        void Completed(object? sender, object args) => completion.TrySetResult(true);
        storyboard.Completed += Completed;
        try
        {
            if (from != null)
            {
                Add(from, entering: false);
            }
            if (to != null)
            {
                Add(to, entering: true);
            }

            storyboard.Begin();
            await completion.Task.WaitAsync(cancellationToken);
        }
        finally
        {
            storyboard.Completed -= Completed;
            try
            {
                storyboard.Stop();
            }
            finally
            {
                foreach (var action in restore)
                {
                    action();
                }
            }
        }

        // Sets each starting value locally so the first frame never shows a page at rest.
        void Add(FrameworkElement visual, bool entering)
        {
            if (Fade)
            {
                var opacity = visual.Opacity;
                restore.Add(() => visual.Opacity = opacity);
                visual.Opacity = entering ? 0 : opacity;
                AddAnimation(visual, "Opacity", entering ? 0 : opacity, entering ? opacity : 0);
            }
            if (SlideDistance != 0)
            {
                var transform = visual.RenderTransform;
                restore.Add(() => visual.RenderTransform = transform);
                var offset = SlideDistance * (entering == forward ? 1 : -1);
                visual.RenderTransform = new TranslateTransform { X = entering ? offset : 0 };
                AddAnimation(visual, "(UIElement.RenderTransform).(TranslateTransform.X)", entering ? offset : 0, entering ? 0 : offset);
            }
        }

        // Targets the visual's properties with the same duration for each effect.
        void AddAnimation(DependencyObject target, string property, double start, double end)
        {
            var animation = new DoubleAnimation
            {
                From = start,
                To = end,
                Duration = new Duration(TimeSpan.FromMilliseconds(Duration))
            };
            Storyboard.SetTarget(animation, target);
            Storyboard.SetTargetProperty(animation, property);
            storyboard.Children.Add(animation);
        }
    }
}
