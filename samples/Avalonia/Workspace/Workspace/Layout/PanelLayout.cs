using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace MvvmDialogs.Samples.Workspace.Layout;

// Arranges floating and edge-docked panels around the document area.
internal class PanelLayout
{
    private const float DefaultWidth = 240;
    private const float DefaultHeight = 130;
    private const float DropZoneSize = 60;
    private const float MinimumPanelWidth = 140;
    private const float MinimumPanelHeight = 100;
    private int _dockOrder;
    private SizeF _documentSize;

    // Gets or sets the available workspace size.
    internal SizeF SurfaceSize { get; set; }

    // Lays out the panels in the workspace and returns the remaining document area.
    internal RectangleF Arrange(IEnumerable<PanelPlacement> panels)
    {
        var documents = new RectangleF(PointF.Empty, SurfaceSize);
        var index = 0;
        foreach (var panel in panels)
        {
            if (panel.DockEdge == null)
            {
                if (panel.FloatingBounds.IsEmpty && !documents.IsEmpty)
                {
                    var offset = index % 6 * 24;
                    panel.FloatingBounds = new(SurfaceSize.Width - DefaultWidth - 16 - offset, 48 + offset, DefaultWidth, DefaultHeight);
                }
                panel.Bounds = Fit(panel.FloatingBounds);
            }
            index++;
        }
        foreach (var panel in panels.Where(panel => panel.DockEdge.HasValue).OrderBy(panel => panel.DockOrder))
        {
            panel.Bounds = TakeStrip(ref documents, panel.DockEdge!.Value, panel.FloatingBounds.Size);
        }
        _documentSize = documents.Size;
        return documents;
    }

    // Docks a floating panel when the document area has space for a strip.
    internal void Dock(PanelPlacement panel, PanelDockEdge edge, RectangleF documents)
    {
        if (documents.IsEmpty)
        {
            return;
        }
        panel.DockEdge = edge;
        panel.DockOrder = ++_dockOrder;
    }

    // Reserve a strip on the requested edge of the remaining rectangle.
    private static RectangleF TakeStrip(ref RectangleF area, PanelDockEdge edge, SizeF preferredSize)
    {
        if (edge is PanelDockEdge.Left or PanelDockEdge.Right)
        {
            var width = Math.Min(preferredSize.Width, area.Width);
            var strip = edge == PanelDockEdge.Left ? new RectangleF(area.Left, area.Top, width, area.Height) : new RectangleF(area.Right - width, area.Top, width, area.Height);
            area.Width -= width;
            if (edge == PanelDockEdge.Left)
            {
                area.X = strip.Right;
            }
            return strip;
        }
        else
        {
            var height = Math.Min(preferredSize.Height, area.Height);
            var strip = edge == PanelDockEdge.Top ? new RectangleF(area.Left, area.Top, area.Width, height) : new RectangleF(area.Left, area.Bottom - height, area.Width, height);
            area.Height -= height;
            if (edge == PanelDockEdge.Top)
            {
                area.Y = strip.Bottom;
            }
            return strip;
        }
    }

    // Starts moving a panel and returns its bounds after undocking.
    // The panel being moved.
    // The pointer in workspace coordinates, when available.
    // The bounds displayed when the drag began.
    // The origin for the drag.
    internal RectangleF BeginMove(PanelPlacement panel, PointF? pointer, RectangleF displayed)
    {
        if (panel.DockEdge == null)
        {
            return displayed;
        }

        panel.DockEdge = null;
        var floating = Fit(panel.FloatingBounds);
        var location = displayed.Location;
        if (pointer.HasValue)
        {
            var x = pointer.Value.X;
            var y = pointer.Value.Y;
            location = new(
                x - Math.Clamp(x - displayed.Left, 0, floating.Width),
                y - Math.Clamp(y - displayed.Top, 0, floating.Height));
        }
        panel.FloatingBounds = Fit(new(location, floating.Size));
        return panel.FloatingBounds;
    }

    // Moves a floating panel within the workspace.
    // The panel being moved.
    // The bounds at the start of the drag.
    // The pointer displacement.
    internal void Move(PanelPlacement panel, RectangleF origin, SizeF delta)
    {
        origin.Offset(delta.Width, delta.Height);
        panel.FloatingBounds = Fit(origin);
    }

    // Finds the docking edge from the pointer and the dragged panel's bounds.
    // The panel bounds at the start of the drag.
    // The pointer position at the start of the drag.
    // The pointer in workspace coordinates.
    // Whether the gesture supplied an absolute pointer location.
    // The drop edge, if reached by the panel or the pointer.
    internal PanelDockEdge? GetDropEdge(RectangleF origin, PointF start, PointF pointer, bool usePointer = true)
    {
        var dx = pointer.X - start.X;
        var dy = pointer.Y - start.Y;
        origin.Offset(dx, dy);
        var left = DropDistance(usePointer ? pointer.X : null, origin.Left, dx < 0);
        var top = DropDistance(usePointer ? pointer.Y : null, origin.Top, dy < 0);
        var right = DropDistance(usePointer ? SurfaceSize.Width - pointer.X : null, SurfaceSize.Width - origin.Right, dx > 0);
        var bottom = DropDistance(usePointer ? SurfaceSize.Height - pointer.Y : null, SurfaceSize.Height - origin.Bottom, dy > 0);
        var minimum = Math.Min(Math.Min(left, right), Math.Min(top, bottom));
        return minimum >= DropZoneSize ? null :
            minimum == left ? PanelDockEdge.Left :
            minimum == right ? PanelDockEdge.Right :
            minimum == top ? PanelDockEdge.Top : PanelDockEdge.Bottom;
    }

    // Use the approaching panel edge when the gesture only reports movement.
    private static float DropDistance(float? pointerDistance, float panelDistance, bool towardEdge)
    {
        if (!pointerDistance.HasValue)
        {
            return towardEdge ? panelDistance : float.PositiveInfinity;
        }
        return towardEdge && panelDistance <= 0 ? Math.Min(pointerDistance.Value, panelDistance) : pointerDistance.Value;
    }

    // Resizes a floating panel or changes its requested dock thickness.
    // The panel being resized.
    // The displayed bounds at the start of the drag.
    // The pointer displacement.
    // The panel's saved size at the start of the drag.
    internal void Resize(PanelPlacement panel, RectangleF origin, SizeF delta, SizeF preferredSize)
    {
        var floating = panel.FloatingBounds;
        if (panel.DockEdge is PanelDockEdge.Left or PanelDockEdge.Right)
        {
            var change = panel.DockEdge == PanelDockEdge.Right ? -delta.Width : delta.Width;
            var available = panel.Bounds.Width + _documentSize.Width;
            floating.Width = change == 0 ? preferredSize.Width : ResizeLength(origin.Width + change, Math.Min(origin.Width, MinimumPanelWidth), available);
        }
        else if (panel.DockEdge is PanelDockEdge.Top or PanelDockEdge.Bottom)
        {
            var change = panel.DockEdge == PanelDockEdge.Bottom ? -delta.Height : delta.Height;
            var available = panel.Bounds.Height + _documentSize.Height;
            floating.Height = change == 0 ? preferredSize.Height : ResizeLength(origin.Height + change, Math.Min(origin.Height, MinimumPanelHeight), available);
        }
        else
        {
            floating = new(
                origin.X,
                origin.Y,
                ResizeLength(origin.Width + delta.Width, MinimumPanelWidth, SurfaceSize.Width - origin.Left),
                ResizeLength(origin.Height + delta.Height, MinimumPanelHeight, SurfaceSize.Height - origin.Top));
        }
        panel.FloatingBounds = floating;
    }

    // Keep a manual resize within the surface and preserve a usable grip when there is room.
    private static float ResizeLength(float length, float minimum, float available)
    {
        available = Math.Max(0, available);
        return Math.Clamp(length, Math.Min(minimum, available), available);
    }

    // Keep the panel visible when the workspace changes size.
    private RectangleF Fit(RectangleF bounds)
    {
        var width = Math.Min(bounds.Width, SurfaceSize.Width);
        var height = Math.Min(bounds.Height, SurfaceSize.Height);
        return new(
            Math.Clamp(bounds.X, 0, SurfaceSize.Width - width),
            Math.Clamp(bounds.Y, 0, SurfaceSize.Height - height),
            width,
            height);
    }
}
