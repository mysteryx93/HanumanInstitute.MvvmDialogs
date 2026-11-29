using System.Collections.Generic;
using System.Collections.Specialized;
using System.Drawing;
using System.Linq;
using MvvmDialogs.Samples.Workspace.Layout;
using MvvmDialogs.Samples.Workspace.ViewModels;

namespace MvvmDialogs.Samples.Workspace.Views;

/// <summary>
/// Presents the workspace panels as movable, edge-dockable views.
/// </summary>
public partial class PanelHost
{
    private readonly Dictionary<PanelViewModel, PanelPlacement> _placements = new(ReferenceEqualityComparer.Instance);
    private readonly PanelLayout _layout = new();
    private MainViewModel? _model;
    private int _zIndex = 1;
    private PanelPlacement? _dragging;
    private RectangleF _dragOrigin;
    private SizeF _dragPreferredSize;
    private PointF _dragStart;
    private bool _dragHasPointer;
    private bool _resizing;
    private bool _dragStarted;

    // Follow the current workspace and keep its placement through temporary unloads.
    private void BindPanels(MainViewModel? model)
    {
        if (ReferenceEquals(_model, model))
        {
            return;
        }
        if (_model != null)
        {
            _model.Panels.CollectionChanged -= PanelsChanged;
            _model.Panels.PropertyChanged -= PanelSelectionChanged;
            SetPanelItems(null);
        }
        CancelDrag();
        _model = model;
        if (model == null)
        {
            return;
        }

        model.Panels.CollectionChanged += PanelsChanged;
        model.Panels.PropertyChanged += PanelSelectionChanged;
        RefreshPlacements();
        SetPanelItems(model);
        BringCurrentPanelForward();
        ArrangeCards();
    }

    // Reconcile geometry with the source and let the item host manage its visuals.
    private void PanelsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RefreshPlacements();
        ArrangeCards();
    }

    // Preserve placement for open panels, including those temporarily filtered out.
    private void RefreshPlacements()
    {
        if (_model is not { } model)
        {
            return;
        }
        var openPanels = model.Panels.Source.ToHashSet(ReferenceEqualityComparer.Instance);
        foreach (var panel in _placements.Keys.Where(panel => !openPanels.Contains(panel)).ToArray())
        {
            if (ReferenceEquals(_dragging, _placements[panel]))
            {
                CancelDrag();
            }
            _placements.Remove(panel);
        }
        foreach (var panel in model.Panels)
        {
            if (!_placements.ContainsKey(panel))
            {
                _placements.Add(
                    panel,
                    new PanelPlacement
                    {
                        ZIndex = ++_zIndex
                    });
            }
        }
    }

    // Selection changes can come from a panel's content or from the workspace.
    private void PanelSelectionChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.Panels.CurrentItem) || string.IsNullOrEmpty(e.PropertyName))
        {
            BringCurrentPanelForward();
            ArrangeCards();
        }
    }

    // Translate workspace selection into the floating panel stacking order.
    private void BringCurrentPanelForward()
    {
        if (_model?.Panels.CurrentItem is { } panel && _placements.TryGetValue(panel, out var placement))
        {
            placement.ZIndex = ++_zIndex;
        }
    }

    // Activate only a panel that still belongs to the current host.
    private void ActivatePanel(PanelViewModel panel)
    {
        if (_model is { } model && model.Panels.Contains(panel))
        {
            model.Panels.CurrentItem = panel;
        }
    }

    // Reapply panel bounds and the editor inset after a resize.
    private void ResizeSurface(float width, float height)
    {
        var size = new SizeF(Math.Max(0, width), Math.Max(0, height));
        if (_layout.SurfaceSize == size)
        {
            return;
        }
        _layout.SurfaceSize = size;
        ArrangeCards();
    }

    // Use only the cards in the workspace's visible panel list.
    private IEnumerable<PanelPlacement> VisiblePlacements =>
        _model?.Panels.Where(_placements.ContainsKey).Select(panel => _placements[panel]) ?? [];

    // Lay out the panels and document area from the same workspace bounds.
    private void ArrangeCards() => ApplyLayout(_layout.Arrange(VisiblePlacements), _layout.SurfaceSize);

    // Bring the panel forward and start a drag in the workspace's coordinate space.
    private void BeginDrag(PanelViewModel panel, PanelPlacement placement, PointF? pointer, bool resizing)
    {
        ActivatePanel(panel);
        _dragging = placement;
        _dragStart = pointer ?? PointF.Empty;
        _dragHasPointer = pointer.HasValue;
        _resizing = resizing;
        _dragStarted = false;
        _dragOrigin = placement.Bounds;
        _dragPreferredSize = placement.FloatingBounds.Size;
        ArrangeCards();
    }

    // Move or resize the captured card.
    private void ContinueDrag(PointF pointer)
    {
        if (_dragging is not { } panel)
        {
            return;
        }
        var delta = new SizeF(pointer.X - _dragStart.X, pointer.Y - _dragStart.Y);
        if (!_dragStarted)
        {
            if (Math.Max(Math.Abs(delta.Width), Math.Abs(delta.Height)) < 3)
            {
                return;
            }
            _dragStarted = true;
            if (!_resizing)
            {
                _dragOrigin = _layout.BeginMove(panel, _dragHasPointer ? _dragStart : null, _dragOrigin);
                ShowDropTargets(true);
            }
        }
        if (_resizing)
        {
            _layout.Resize(panel, _dragOrigin, delta, _dragPreferredSize);
        }
        else
        {
            _layout.Move(panel, _dragOrigin, delta);
        }
        ArrangeCards();
    }

    // Dock a moved card when it reaches an edge target.
    private void EndDrag(PointF pointer)
    {
        if (_dragging is { } panel && _dragStarted && !_resizing &&
            _layout.GetDropEdge(_dragOrigin, _dragStart, pointer, _dragHasPointer) is { } edge)
        {
            _layout.Dock(panel, edge, _layout.Arrange(VisiblePlacements));
            ArrangeCards();
        }
        CancelDrag();
    }

    // Dismiss the edge targets when a drag ends or gets interrupted.
    private void CancelDrag()
    {
        _dragging = null;
        ShowDropTargets(false);
    }

    private partial void SetPanelItems(MainViewModel? model);
    private partial void ApplyLayout(RectangleF documents, SizeF surfaceSize);
    private partial void ShowDropTargets(bool visible);
}
