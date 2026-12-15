using System.Threading;

namespace HanumanInstitute.MvvmDialogs.WinUI.Navigation;

/// <summary>
/// A page transition that changes pages without animation.
/// Set it on a page with PageNavigation.Transition to skip the window's animation.
/// </summary>
public class NullTransition : INavigationPageTransition<FrameworkElement>
{
    /// <summary>
    /// Gets a shared instance.
    /// </summary>
    public static NullTransition Instance { get; } = new();

    /// <inheritdoc />
    public Task AnimateAsync(FrameworkElement? from, FrameworkElement? to, bool forward, CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
