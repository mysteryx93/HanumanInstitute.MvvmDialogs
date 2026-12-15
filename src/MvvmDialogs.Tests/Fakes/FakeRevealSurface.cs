namespace HanumanInstitute.MvvmDialogs.Tests.Navigation;

public class FakeRevealSurface(bool handleCancellation = false) : FakeNavigationSurface, INavigationTransition
{
    private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public CancellationToken Token { get; private set; }

    public async Task TransitionAsync(NavigationTransitionContext context, CancellationToken cancellationToken)
    {
        Token = cancellationToken;
        context.SwitchPage();
        try
        {
            await _release.Task.WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (handleCancellation)
        {
        }
    }

    public void Release() => _release.SetResult();
}
