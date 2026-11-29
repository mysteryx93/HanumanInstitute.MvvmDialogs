using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace MvvmDialogs.Samples.Workspace.ViewModels;

/// <summary>
/// Counts seconds while panel A is open.
/// </summary>
public partial class PanelAViewModel : PanelViewModel, IViewLoaded, IViewClosed
{
    private IDisposable? _timer;
    private int _seconds;

    [Reactive]
    public partial string OpenFor { get; private set; } = "Open for 0:00";

    public void OnLoaded() => _timer ??= Signal.Interval(TimeSpan.FromSeconds(1), RxSchedulers.MainThreadScheduler)
        .Subscribe(_ => OpenFor = $"Open for {++_seconds / 60}:{_seconds % 60:00}");

    public void OnClosed()
    {
        _timer?.Dispose();
        _timer = null;
    }
}
