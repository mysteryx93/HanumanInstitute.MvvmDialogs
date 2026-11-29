using Microsoft.UI.Xaml.Controls;
using MvvmDialogs.Samples.Workspace.ViewModels;

namespace MvvmDialogs.Samples.Workspace;

/// <summary>
/// Displays the tool view for the panel in its data context.
/// </summary>
public partial class ToolPaneView : UserControl
{
    /// <summary>
    /// Loads the available panel templates.
    /// </summary>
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
