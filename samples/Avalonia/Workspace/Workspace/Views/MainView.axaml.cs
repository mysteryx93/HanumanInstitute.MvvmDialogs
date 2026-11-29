namespace AvaloniaWorkspace.Views;

/// <summary>
/// Displays the document tabs and tool panels.
/// </summary>
public partial class MainView : UserControl
{
    /// <summary>
    /// Loads the workspace layout.
    /// </summary>
    public MainView()
    {
        InitializeComponent();
        PanelsArea.Documents = DocumentsArea;
    }
}
