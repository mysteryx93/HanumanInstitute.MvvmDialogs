namespace AvaloniaWorkspace.Views;

public partial class MainView : UserControl
{
    public MainView()
    {
        InitializeComponent();
        PanelsArea.Documents = DocumentsArea;
    }
}
