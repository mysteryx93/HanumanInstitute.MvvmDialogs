using ReactiveUI.Primitives;

namespace MvvmDialogs.Samples.Workspace.ViewModels;

/// <summary>
/// Supplies a dockable panel's title and close request.
/// </summary>
public abstract partial class PanelViewModel : ReactiveObject, ICloseable
{
    [Reactive]
    public partial string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets the accessible label for the close button.
    /// </summary>
    public string CloseLabel => $"Close {Title}";

    public event EventHandler? RequestClose;

    /// <summary>
    /// Requests closure of this panel through its workspace.
    /// </summary>
    public ReactiveCommand<RxVoid, RxVoid> CloseCommand => field ??= ReactiveCommand.Create(Close);

    public void Close() => RequestClose?.Invoke(this, EventArgs.Empty);
}
