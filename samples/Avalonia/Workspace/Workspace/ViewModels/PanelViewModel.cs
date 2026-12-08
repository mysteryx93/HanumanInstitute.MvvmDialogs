using ReactiveUI.Primitives;

namespace MvvmDialogs.Samples.Workspace.ViewModels;

public abstract partial class PanelViewModel : ReactiveObject, ICloseable
{
    [Reactive]
    public partial string Title { get; set; } = string.Empty;

    public string CloseLabel => $"Close {Title}";

    public event EventHandler? RequestClose;

    public ReactiveCommand<RxVoid, RxVoid> CloseCommand => field ??= ReactiveCommand.Create(Close);

    public void Close() => RequestClose?.Invoke(this, EventArgs.Empty);
}
