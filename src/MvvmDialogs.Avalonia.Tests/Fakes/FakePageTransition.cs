using Avalonia.Animation;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

// Records the slot contents and direction of each animation.
public class FakePageTransition : IPageTransition
{
    public List<(bool Forward, object From, object To)> Steps { get; } = [];

    public Task Start(Visual from, Visual to, bool forward, CancellationToken cancellationToken)
    {
        Steps.Add((forward, (from as ContentControl)?.Content, (to as ContentControl)?.Content));
        return Task.CompletedTask;
    }
}
