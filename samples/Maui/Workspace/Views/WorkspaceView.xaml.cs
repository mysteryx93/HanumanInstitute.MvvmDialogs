namespace MauiWorkspace.Views;

public partial class WorkspaceView : ContentView
{
    public WorkspaceView()
    {
        InitializeComponent();
        PanelsArea.Documents = DocumentsArea;
    }
}
