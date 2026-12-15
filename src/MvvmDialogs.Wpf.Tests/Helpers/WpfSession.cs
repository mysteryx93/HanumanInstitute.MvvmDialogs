namespace HanumanInstitute.MvvmDialogs.Wpf.Tests;

/// <summary>
/// Hosts WPF windows on a dedicated STA dispatcher for the test class.
/// </summary>
public class WpfSession : IAsyncDisposable
{
    private readonly TaskCompletionSource<Dispatcher> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Starts the dispatcher and creates the test application's lifetime.
    /// </summary>
    public WpfSession()
    {
        var thread = new Thread(() =>
        {
            try
            {
                var dispatcher = Dispatcher.CurrentDispatcher;
                _ = new Application
                {
                    ShutdownMode = ShutdownMode.OnExplicitShutdown
                };
                _ready.SetResult(dispatcher);
                Dispatcher.Run();
            }
            catch (Exception e)
            {
                _ready.TrySetException(e);
            }
        })
        {
            IsBackground = true
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    public Task RunAsync(Action test) => RunAsync(() =>
    {
        test();
        return Task.CompletedTask;
    });

    // Runs a test on the WPF thread with its dispatcher active.
    public async Task RunAsync(Func<Task> test)
    {
        var timeout = TimeSpan.FromSeconds(10);
        var dispatcher = await _ready.Task.WaitAsync(timeout);
        await dispatcher.InvokeAsync(test).Task.Unwrap().WaitAsync(timeout);
    }
    public async ValueTask DisposeAsync()
    {
        var dispatcher = await _ready.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await dispatcher.InvokeAsync(() =>
        {
            Application.Current.Shutdown();
            dispatcher.BeginInvokeShutdown(DispatcherPriority.ApplicationIdle);
        }).Task.WaitAsync(TimeSpan.FromSeconds(10));
    }
}
