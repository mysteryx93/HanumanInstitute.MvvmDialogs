using Avalonia.Controls.Presenters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.VisualTree;
using MvvmDialogs.Samples.Workspace.Layout;
using MvvmDialogs.Samples.Workspace.ViewModels;
using PointF = System.Drawing.PointF;
using RectangleF = System.Drawing.RectangleF;
using SizeF = System.Drawing.SizeF;

namespace MvvmDialogs.Samples.Workspace.Controls;

public partial class PanelHost : UserControl
{
    private IPointer? _dragPointer;

    public PanelHost()
    {
        InitializeComponent();
        AttachedToVisualTree += (_, _) => BindPanels(DataContext as MainViewModel);
        DetachedFromVisualTree += (_, _) => BindPanels(null);
        DataContextChanged += (_, _) =>
        {
            if (this.IsAttachedToVisualTree())
            {
                BindPanels(DataContext as MainViewModel);
            }
        };
        SizeChanged += (_, args) => ResizeSurface((float)args.NewSize.Width, (float)args.NewSize.Height);
    }

    /// <summary>
    /// Identifies the element that shows the documents.
    /// </summary>
    public static readonly StyledProperty<Control?> DocumentsProperty =
        AvaloniaProperty.Register<PanelHost, Control?>(nameof(Documents));

    /// <summary>
    /// Gets or sets the element that shows the documents in the area the panels leave free.
    /// </summary>
    public Control? Documents
    {
        get => GetValue(DocumentsProperty);
        set => SetValue(DocumentsProperty, value);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == DocumentsProperty)
        {
            ArrangeCards();
        }
    }

    // Generate and remove cards through the platform's items host.
    private partial void SetPanelItems(MainViewModel? model) =>
        PanelItems.ItemsSource = model?.Panels;

    // Observe pointer presses even when a child handles them.
    private void OnCardLoaded(object? sender, RoutedEventArgs args)
    {
        if (sender is Border card)
        {
            card.Loaded -= OnCardLoaded;
            card.AddHandler(PointerPressedEvent, OnPanelPressed, RoutingStrategies.Tunnel);
        }
        ArrangeCards();
    }

    // Activate the panel at the original pointer target.
    private void OnPanelPressed(object? sender, PointerPressedEventArgs args)
    {
        if (sender is Control card && args.GetCurrentPoint(card).Properties.IsLeftButtonPressed)
        {
            OnPanelInput(card, args);
        }
    }

    // Activate the panel whose current item received focus or input.
    private void OnPanelInput(object? sender, RoutedEventArgs args)
    {
        if (sender is Control { DataContext: PanelViewModel panel })
        {
            ActivatePanel(panel);
        }
    }

    // Position generated item containers and reserve the docked document insets.
    private partial void ApplyLayout(RectangleF documents, SizeF surfaceSize)
    {
        foreach (var (panel, placement) in _placements)
        {
            if (PanelItems.ContainerFromItem(panel) is not ContentPresenter container)
            {
                continue;
            }
            var bounds = placement.Bounds;
            Canvas.SetLeft(container, bounds.X);
            Canvas.SetTop(container, bounds.Y);
            container.Width = bounds.Width;
            container.Height = bounds.Height;
            container.IsVisible = !bounds.IsEmpty;
            container.ZIndex = placement.DockEdge == null ? placement.ZIndex : 0;
            if (container.Child is Border { Tag: Border grip })
            {
                grip.HorizontalAlignment = placement.DockEdge == PanelDockEdge.Right ? HorizontalAlignment.Left : HorizontalAlignment.Right;
                grip.VerticalAlignment = placement.DockEdge == PanelDockEdge.Bottom ? VerticalAlignment.Top : VerticalAlignment.Bottom;
            }
        }
        if (Documents != null)
        {
            Documents.IsVisible = !documents.IsEmpty;
            Documents.Margin = new(documents.Left, documents.Top, surfaceSize.Width - documents.Right, surfaceSize.Height - documents.Bottom);
        }
    }

    // Draw the docking targets only while a panel is moving.
    private partial void ShowDropTargets(bool visible) => DropTargets.IsVisible = visible;

    // Capture the named header or grip against the item currently bound to it.
    private void OnDragPressed(object? sender, PointerPressedEventArgs args)
    {
        if (_dragPointer != null || sender is not Control { DataContext: PanelViewModel panel } handle ||
            !_placements.TryGetValue(panel, out var placement) ||
            !args.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }
        args.Pointer.Capture(handle);
        _dragPointer = args.Pointer;
        BeginDrag(panel, placement, ToPoint(args.GetPosition(this)), resizing: handle.Name == "Grip");
        args.Handled = true;
    }

    // Move the panel under its captured pointer.
    private void OnDragMoved(object? sender, PointerEventArgs args)
    {
        if (ReferenceEquals(_dragPointer, args.Pointer))
        {
            ContinueDrag(ToPoint(args.GetPosition(this)));
        }
    }

    // Commit the drop before releasing native capture.
    private void OnDragReleased(object? sender, PointerReleasedEventArgs args)
    {
        if (ReferenceEquals(_dragPointer, args.Pointer))
        {
            _dragPointer = null;
            EndDrag(ToPoint(args.GetPosition(this)));
            args.Pointer.Capture(null);
        }
    }

    // Cancel a drag interrupted by native input.
    private void OnDragCaptureLost(object? sender, PointerCaptureLostEventArgs args)
    {
        if (ReferenceEquals(_dragPointer, args.Pointer))
        {
            _dragPointer = null;
            CancelDrag();
        }
    }

    // Convert Avalonia coordinates for the shared layout.
    private static PointF ToPoint(Point point) => new((float)point.X, (float)point.Y);
}
