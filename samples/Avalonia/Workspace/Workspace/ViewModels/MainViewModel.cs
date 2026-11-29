using HanumanInstitute.MvvmDialogs.Collections;
using ReactiveUI.Primitives;

namespace MvvmDialogs.Samples.Workspace.ViewModels;

/// <summary>
/// Opens panels and manages the window's document tabs.
/// </summary>
/// <param name="dialogs">Creates panel and document ViewModels.</param>
public class MainViewModel(IDialogService dialogs) : ReactiveObject, IViewClosing
{
    private int _nextPanel;
    private int _nextDocument;

    // Gets the services used to present dialogs owned by this workspace.
    protected IDialogService Dialogs { get; } = dialogs;

    /// <summary>
    /// Gets the open documents and the selected tab.
    /// </summary>
    public IWorkspaceCollectionView<DocumentViewModel> Documents { get; } = new WorkspaceCollectionView<DocumentViewModel>();

    /// <summary>
    /// Gets the panels hosted by a collection-backed view.
    /// </summary>
    public IWorkspaceCollectionView<PanelViewModel> Panels { get; } = new WorkspaceCollectionView<PanelViewModel>();

    /// <summary>
    /// Opens a document in the workspace.
    /// </summary>
    public ReactiveCommand<RxVoid, RxVoid> OpenDocumentCommand => field ??= ReactiveCommand.Create(OpenDocument);

    /// <summary>
    /// Opens the clock panel.
    /// </summary>
    public ReactiveCommand<RxVoid, RxVoid> OpenPanelACommand => field ??= ReactiveCommand.Create(OpenPanelA);

    /// <summary>
    /// Opens the confirmation panel.
    /// </summary>
    public ReactiveCommand<RxVoid, RxVoid> OpenPanelBCommand => field ??= ReactiveCommand.Create(OpenPanelB);

    private void OpenPanelA()
    {
        var panel = Dialogs.CreateViewModel<PanelAViewModel>();
        panel.Title = $"Panel A {++_nextPanel}";
        AddPanel(panel);
    }

    private void OpenPanelB()
    {
        var panel = Dialogs.CreateViewModel<PanelBViewModel>();
        panel.Title = $"Panel B {++_nextPanel}";
        panel.Owner = this;
        AddPanel(panel);
    }

    // Show the added tool pane alongside the active document.
    private void AddPanel(PanelViewModel panel)
    {
        Panels.Add(panel);
        Panels.CurrentItem = panel;
    }

    private void OpenDocument()
    {
        var document = Dialogs.CreateViewModel<DocumentViewModel>();
        document.Title = $"Document {++_nextDocument}";
        document.Owner = this;
        Documents.Add(document);
        Documents.CurrentItem = document;
    }

    /// <inheritdoc />
    public void OnClosing(CancelEventArgs e) => e.Cancel = Documents.Source.Count > 0 || Panels.Source.Count > 0;

    /// <inheritdoc />
    public async Task OnClosingAsync(CancelEventArgs e) =>
        e.Cancel = !await Panels.RequestCloseAllAsync() || !await Documents.RequestCloseAllAsync();
}
