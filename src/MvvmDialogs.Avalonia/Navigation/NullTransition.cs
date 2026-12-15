using System.Threading;
using Avalonia.Animation;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Navigation;

/// <summary>
/// A page transition that changes pages without animation.
/// Set it on a page with PageNavigation.Transition to skip the presenter's animation.
/// </summary>
public class NullTransition : IPageTransition
{
    /// <summary>
    /// Gets a shared instance.
    /// </summary>
    public static NullTransition Instance { get; } = new();

    /// <inheritdoc />
    public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
    {
        if (to != null)
        {
            to.IsVisible = true;
        }
        if (from != null)
        {
            from.IsVisible = false;
        }
        return Task.CompletedTask;
    }
}
