using System.Drawing;

namespace MvvmDialogs.Samples.Workspace.Layout;

// Stores a tool panel's floating bounds and its current placement.
internal class PanelPlacement
{
    internal int ZIndex { get; set; }

    internal RectangleF FloatingBounds { get; set; }

    internal int DockOrder { get; set; }

    internal RectangleF Bounds { get; set; }

    internal PanelDockEdge? DockEdge { get; set; }
}
