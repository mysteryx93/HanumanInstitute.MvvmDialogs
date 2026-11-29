namespace WpfWorkspace.Views;

/// <summary>
/// Displays the document tabs and tool panels.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>
    /// Loads the workspace layout.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
        PanelsArea.Documents = DocumentsArea;
    }
}
