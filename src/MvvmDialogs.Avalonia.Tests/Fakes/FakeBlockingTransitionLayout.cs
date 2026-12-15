using System.Threading.Channels;

namespace HanumanInstitute.MvvmDialogs.Avalonia.Tests;

public class FakeBlockingTransitionLayout : UserControl, INavigationTransition
{
    private readonly Channel<(TaskCompletionSource Release, Task Done)> _pending = Channel.CreateUnbounded<(TaskCompletionSource, Task)>();

    public Task TransitionAsync(NavigationTransitionContext context, CancellationToken cancellationToken)
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var done = CommitAsync();
        _pending.Writer.TryWrite((release, done));
        return done;

        async Task CommitAsync()
        {
            await release.Task.WaitAsync(TimeSpan.FromSeconds(3), cancellationToken);
            context.SwitchPage();
        }
    }

    public async Task ReleaseAsync()
    {
        var (release, done) = await _pending.Reader.ReadAsync(TestContext.Current.CancellationToken)
            .AsTask().WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);
        release.SetResult();
        await done;
    }
}
