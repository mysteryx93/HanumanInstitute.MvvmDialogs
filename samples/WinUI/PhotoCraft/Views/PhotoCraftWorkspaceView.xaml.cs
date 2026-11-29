using Microsoft.UI.Xaml.Controls;

namespace MvvmDialogs.Samples.PhotoCraft;

/// <summary>
/// Hosts the tabs that control open PhotoCraft canvases.
/// </summary>
public partial class PhotoCraftWorkspaceView : StartupWindow
{
    /// <summary>
    /// Loads the launcher markup.
    /// </summary>
    public PhotoCraftWorkspaceView() => InitializeComponent();

    // Close the canvas belonging to the clicked tab, including an inactive one.
    private async void OnCanvasCloseRequested(TabView sender, TabViewTabCloseRequestedEventArgs args)
    {
        if (sender.DataContext is PhotoCraftWorkspaceViewModel workspace && args.Item is PhotoCraftTabViewModel canvas)
        {
            await workspace.Documents.RequestCloseAsync(canvas);
        }
    }
}
