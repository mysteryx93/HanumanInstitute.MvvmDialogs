using System.Drawing;

namespace MvvmDialogs.Samples.Workspace.Layout;

/// <summary>
/// Stores a tool panel's floating bounds and its current placement.
/// </summary>
public class PanelPlacement
{
    /// <summary>
    /// Gets or sets the stacking order of a floating panel.
    /// </summary>
    public int ZIndex { get; set; }

    /// <summary>
    /// Gets or sets the preferred bounds when the panel floats.
    /// </summary>
    public RectangleF FloatingBounds { get; set; }

    /// <summary>
    /// Gets the order in which the layout reserves space for docked panels.
    /// </summary>
    public int DockOrder { get; internal set; }

    /// <summary>
    /// Gets the bounds calculated by the last layout pass.
    /// </summary>
    public RectangleF Bounds { get; internal set; }

    /// <summary>
    /// Gets the docked edge, or null when the panel floats.
    /// </summary>
    public PanelDockEdge? DockEdge { get; internal set; }
}
