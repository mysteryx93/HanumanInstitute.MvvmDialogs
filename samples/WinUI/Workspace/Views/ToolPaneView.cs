using Microsoft.UI.Xaml.Controls;
using MvvmDialogs.Samples.Workspace.ViewModels;

namespace MvvmDialogs.Samples.Workspace;

public partial class ToolPaneView : UserControl
{
    public ToolPaneView()
    {
        InitializeComponent();
        DataContextChanged += (_, args) =>
        {
            var key = args.NewValue switch
            {
                PanelAViewModel => "Clock",
                PanelBViewModel => "Confirmation",
                _ => null
            };
            ToolContent.ContentTemplate = key == null ? null : (DataTemplate)Resources[key];
            ToolContent.Content = key == null ? null : args.NewValue;
        };
    }
}
