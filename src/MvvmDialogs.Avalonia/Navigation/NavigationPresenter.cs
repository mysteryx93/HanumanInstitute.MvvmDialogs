using System.Threading;
using Avalonia.Animation;
using Avalonia.Data;
using Avalonia.VisualTree;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Navigation;

/// <summary>
/// Displays the navigation manager's current page and runs transitions around page changes.
/// </summary>
public class NavigationPresenter : Border, INavigationTransition
{
    private readonly ContentControl _page = new();

    /// <summary>
    /// Creates a presenter that binds to the navigation manager inherited from the root.
    /// </summary>
    public NavigationPresenter()
    {
        ClipToBounds = true;
        Child = _page;
        _page.Bind(ContentControl.ContentProperty, new Binding(nameof(NavigationManager.CurrentView)));
    }

    /// <summary>
    /// Gets or sets the animation for page changes. Set it before attaching the navigation root.
    /// </summary>
    public IPageTransition? PageTransition { get; set; }

    /// <inheritdoc />
    public async Task TransitionAsync(Func<bool> commit, bool forward, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (PageTransition is not { } transition || _page.Content == null ||
            !this.IsAttachedToVisualTree() || Bounds.Width <= 0 || Bounds.Height <= 0)
        {
            commit();
            return;
        }

        var hitTestVisible = _page.IsHitTestVisible;
        var visible = _page.IsVisible;
        var transform = _page.RenderTransform;
        var opacity = _page.Opacity;
        _page.SetCurrentValue(IsHitTestVisibleProperty, false);
        try
        {
            await transition.Start(_page, null, forward, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (commit())
            {
                await transition.Start(null, _page, forward, cancellationToken);
            }
        }
        finally
        {
            _page.SetCurrentValue(RenderTransformProperty, transform);
            _page.SetCurrentValue(OpacityProperty, opacity);
            _page.SetCurrentValue(IsVisibleProperty, visible);
            _page.SetCurrentValue(IsHitTestVisibleProperty, hitTestVisible);
        }
    }
}
