using System.Drawing;

namespace MvvmDialogs.Samples.Workspace.Layout;

// Stores a tool panel's floating bounds and its current placement.
internal class PanelPlacement
{
    // Gets or sets the stacking order of the floating panel.
    internal int ZIndex { get; set; }

    // Gets or sets the panel's floating position and preferred size.
    internal RectangleF FloatingBounds { get; set; }

    // Gets or sets the order in which the panel was docked.
    internal int DockOrder { get; set; }

    // Gets or sets the bounds assigned by the workspace.
    internal RectangleF Bounds { get; set; }

    // Gets or sets the edge the panel occupies when docked.
    internal PanelDockEdge? DockEdge { get; set; }
}
