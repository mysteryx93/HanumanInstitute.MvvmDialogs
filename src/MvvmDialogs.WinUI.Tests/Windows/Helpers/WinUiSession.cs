using System.Threading;
using Microsoft.UI.Dispatching;
#if !WINDOWS
using Uno.UI.Hosting;
#endif

namespace HanumanInstitute.MvvmDialogs.WinUI.Tests;

public partial class WinUiSession : IAsyncDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);
    private readonly TaskCompletionSource<DispatcherQueue> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public WinUiSession()
    {
        var thread = new Thread(Start) { IsBackground = true };
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }
        thread.Start();
    }

    private void Start()
    {
        try
        {
#if WINDOWS
            WinRT.ComWrappersSupport.InitializeComWrappers();
            Application.Start(_ =>
            {
                var queue = DispatcherQueue.GetForCurrentThread();
                SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(queue));
                new TestApplication(_ready);
            });
#else
            var host = UnoPlatformHostBuilder.Create()
                .App(() => new TestApplication(_ready))
                .UseWin32()
                .Build();
            host.Run();
#endif
            _stopped.TrySetResult();
        }
        catch (Exception error)
        {
            _ready.TrySetException(error);
            _stopped.TrySetException(error);
        }
    }

    public async Task RunAsync(Func<Task> test)
    {
        var token = TestContext.Current.CancellationToken;
        var queue = await _ready.Task.WaitAsync(Timeout, token);
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!queue.TryEnqueue(async () =>
        {
            try
            {
                await test();
                completion.SetResult();
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }))
        {
            throw new InvalidOperationException("The WinUI dispatcher has shut down.");
        }
        await completion.Task.WaitAsync(Timeout, token);
    }

    public async ValueTask DisposeAsync()
    {
        var queue = await _ready.Task.WaitAsync(Timeout);
        queue.TryEnqueue(() => Application.Current.Exit());
        await _stopped.Task.WaitAsync(Timeout);
    }

    private partial class TestApplication(TaskCompletionSource<DispatcherQueue> ready) : Application
    {
        // Keep the dispatcher alive as individual tests close their last window.
        private Window? _anchor;

        protected override void OnLaunched(LaunchActivatedEventArgs args)
        {
#if !WINDOWS
            // Uno needs its control templates to arrange the navigation presenter.
            Resources.MergedDictionaries.Add(new XamlControlsResources());
#endif
            _anchor = new Window();
            ready.SetResult(_anchor.DispatcherQueue);
        }
    }
}
