namespace WpfWorkspace.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        PanelsArea.Documents = DocumentsArea;
    }
}
