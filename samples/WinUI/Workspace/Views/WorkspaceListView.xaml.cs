using Microsoft.UI.Xaml.Controls;
using MvvmDialogs.Samples.Workspace.ViewModels;

namespace MvvmDialogs.Samples.Workspace;

public partial class WorkspaceListView : UserControl
{
    public WorkspaceListView()
    {
        InitializeComponent();
        PanelsArea.Documents = DocumentsArea;
    }

    // Lets the workspace confirm closure before removing a tab.
    private async void OnDocumentCloseRequested(TabView sender, TabViewTabCloseRequestedEventArgs args)
    {
        if (DataContext is MainViewModel workspace && args.Item is DocumentViewModel document)
        {
            await workspace.Documents.RequestCloseAsync(document);
        }
    }
}
