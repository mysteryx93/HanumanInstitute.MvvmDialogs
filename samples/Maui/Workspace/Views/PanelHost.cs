using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using Microsoft.Maui.Graphics;
using MvvmDialogs.Samples.Workspace.Layout;
using MvvmDialogs.Samples.Workspace.ViewModels;
using PointF = System.Drawing.PointF;
using RectangleF = System.Drawing.RectangleF;
using SizeF = System.Drawing.SizeF;

namespace MvvmDialogs.Samples.Workspace.Views;

public partial class PanelHost : AbsoluteLayout
{
    private readonly Dictionary<PanelViewModel, Border> _cards = new(ReferenceEqualityComparer.Instance);
    private INotifyCollectionChanged? _cardItems;
    private PanelViewModel? _pressedPanel;
    private PointF? _pressedPosition;
    private PointF _panOrigin;
    private PointF _panPosition;
    private int? _panId;

    /// <summary>
    /// Loads the panel template and connects the workspace lifecycle.
    /// </summary>
    public PanelHost()
    {
        InitializeComponent();
        Loaded += (_, _) => BindPanels(BindingContext as MainViewModel);
        Unloaded += (_, _) => BindPanels(null);
        BindingContextChanged += (_, _) =>
        {
            if (IsLoaded)
            {
                BindPanels(BindingContext as MainViewModel);
            }
        };
        SizeChanged += (_, _) => ResizeSurface((float)Width, (float)Height);
    }

    // Gets or sets the document area inset by docked panels.
    internal View? Documents { get; set; }

    // Keep cards and documents in the same layout so a card only covers its own bounds.
    private partial void SetPanelItems(MainViewModel? model)
    {
        if (_cardItems != null)
        {
            _cardItems.CollectionChanged -= OnPanelItemsChanged;
        }
        _cardItems = model?.Panels;
        if (_cardItems != null)
        {
            _cardItems.CollectionChanged += OnPanelItemsChanged;
        }
        UpdateCards(model);
    }

    // Reconcile the cards after the workspace has updated their placements.
    private void OnPanelItemsChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        UpdateCards(_model);
        ArrangeCards();
    }

    // Keep existing cards attached when another panel is opened or closed.
    private void UpdateCards(MainViewModel? model)
    {
        var panels = model?.Panels.ToArray() ?? [];
        var visible = panels.ToHashSet(ReferenceEqualityComparer.Instance);
        foreach (var panel in _cards.Keys.Where(panel => !visible.Contains(panel)).ToArray())
        {
            Children.Remove(_cards[panel]);
            _cards.Remove(panel);
        }
        var template = (DataTemplate)Resources["PanelCard"];
        foreach (var panel in panels)
        {
            if (!_cards.ContainsKey(panel))
            {
                var card = (Border)template.CreateContent();
                card.BindingContext = panel;
                _cards.Add(panel, card);
                Children.Add(card);
            }
        }
    }

    // Position generated item containers and reserve the docked document insets.
    private partial void ApplyLayout(RectangleF documents, SizeF surfaceSize)
    {
        foreach (var (panel, card) in _cards)
        {
            if (!_placements.TryGetValue(panel, out var placement))
            {
                continue;
            }
            var bounds = placement.Bounds;
            card.IsVisible = !bounds.IsEmpty;
            AbsoluteLayout.SetLayoutBounds(card, new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height));
            card.ZIndex = placement.DockEdge == null ? placement.ZIndex : 0;
            if (card.FindByName("Grip") is Label grip)
            {
                grip.HorizontalOptions = placement.DockEdge == PanelDockEdge.Right ? LayoutOptions.Start : LayoutOptions.End;
                grip.VerticalOptions = placement.DockEdge == PanelDockEdge.Bottom ? LayoutOptions.Start : LayoutOptions.End;
            }
        }
        if (Documents != null)
        {
            Documents.IsVisible = !documents.IsEmpty;
            SetLayoutBounds((BindableObject)Documents, new Rect(documents.X, documents.Y, documents.Width, documents.Height));
        }
    }

    // Draw the docking targets only while a panel is moving.
    private partial void ShowDropTargets(bool visible) => DropTargets.IsVisible = visible;

    // Activate the panel whose card or content received the input.
    private void OnPanelInput(object? sender, EventArgs args)
    {
        if (sender is Element { BindingContext: PanelViewModel panel })
        {
            ActivatePanel(panel);
        }
    }

    // Remember the pointer origin when the platform provides it.
    private void OnDragPointerPressed(object? sender, PointerEventArgs args)
    {
        if (sender is Element { BindingContext: PanelViewModel panel } && args.GetPosition(this) is { } position)
        {
            _pressedPanel = panel;
            _pressedPosition = new((float)position.X, (float)position.Y);
        }
    }

    // Release the cached origin independently of when the platform ends the pan.
    private void OnDragPointerReleased(object? sender, PointerEventArgs args)
    {
        _pressedPanel = null;
        _pressedPosition = null;
    }

    // Move the panel from its title bar.
    private void OnHeaderPan(object? sender, PanUpdatedEventArgs args) => OnDragPan(sender, args, resizing: false);

    // Resize the panel from the grip.
    private void OnGripPan(object? sender, PanUpdatedEventArgs args) => OnDragPan(sender, args, resizing: true);

    // Use workspace-relative deltas from the active mouse or touch pan.
    private void OnDragPan(object? sender, PanUpdatedEventArgs args, bool resizing)
    {
        if (args.StatusType == GestureStatus.Started && _dragging == null &&
            sender is Element { BindingContext: PanelViewModel panel } && _placements.TryGetValue(panel, out var placement))
        {
            var pointer = ReferenceEquals(_pressedPanel, panel) ? _pressedPosition : null;
            _pressedPanel = null;
            _pressedPosition = null;
            _panOrigin = pointer ?? PointF.Empty;
            _panPosition = _panOrigin;
            _panId = args.GestureId;
            BeginDrag(panel, placement, pointer, resizing);
        }
        else if (_panId == args.GestureId)
        {
            switch (args.StatusType)
            {
                case GestureStatus.Running:
                    _panPosition = new(_panOrigin.X + (float)args.TotalX, _panOrigin.Y + (float)args.TotalY);
                    ContinueDrag(_panPosition);
                    break;
                case GestureStatus.Completed:
                    _panId = null;
                    EndDrag(_panPosition);
                    break;
                case GestureStatus.Canceled:
                    _panId = null;
                    CancelDrag();
                    break;
            }
        }
    }
}
