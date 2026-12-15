namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

public class FakeCustomTransitionLayout : UserControl, INavigationTransition
{
    public List<bool> Directions { get; } = [];

    public Task TransitionAsync(NavigationTransitionContext context, CancellationToken cancellationToken)
    {
        Directions.Add(context.IsForward);
        context.SwitchPage();
        return Task.CompletedTask;
    }
}
