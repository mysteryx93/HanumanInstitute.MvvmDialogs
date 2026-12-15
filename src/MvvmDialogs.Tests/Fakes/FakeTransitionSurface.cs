namespace HanumanInstitute.MvvmDialogs.Tests.Navigation;

public class FakeTransitionSurface : FakeNavigationSurface, INavigationTransition
{
    private TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    // Release commits inline so the next request sees the completed handoff.
    private TaskCompletionSource _release = new();

    public CancellationToken Token { get; private set; }
    public bool Forward { get; private set; }

    public async Task TransitionAsync(NavigationTransitionContext context, CancellationToken cancellationToken)
    {
        Token = cancellationToken;
        Forward = context.IsForward;
        var release = _release.Task;
        _started.SetResult();
        await release.WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);
        context.SwitchPage();
    }

    public Task WaitForStartAsync() => _started.Task.WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);

    public void Release()
    {
        var release = _release;
        _release = new();
        _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        release.SetResult();
    }
}
