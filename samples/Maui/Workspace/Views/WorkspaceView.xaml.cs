namespace MauiWorkspace.Views;

/// <summary>
/// Binds a document editor and floating panels to the shared workspace.
/// </summary>
public partial class WorkspaceView : ContentView
{
    /// <summary>
    /// Loads the document workspace.
    /// </summary>
    public WorkspaceView()
    {
        InitializeComponent();
        PanelsArea.Documents = DocumentsArea;
    }
}
