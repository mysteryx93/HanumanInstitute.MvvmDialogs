using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using MvvmDialogs.Samples.Workspace.Layout;
using MvvmDialogs.Samples.Workspace.ViewModels;
using PointF = System.Drawing.PointF;
using RectangleF = System.Drawing.RectangleF;
using SizeF = System.Drawing.SizeF;

namespace MvvmDialogs.Samples.Workspace.Controls;

public partial class PanelHost : UserControl
{
    private uint? _dragPointer;

    public PanelHost()
    {
        InitializeComponent();
        Loaded += (_, _) => BindPanels(DataContext as MainViewModel);
        Unloaded += (_, _) => BindPanels(null);
        DataContextChanged += (_, args) =>
        {
            if (IsLoaded)
            {
                BindPanels(args.NewValue as MainViewModel);
            }
        };
        SizeChanged += (_, args) => ResizeSurface((float)args.NewSize.Width, (float)args.NewSize.Height);
    }

    /// <summary>
    /// Identifies the element that shows the documents.
    /// </summary>
    public static readonly DependencyProperty DocumentsProperty = DependencyProperty.Register(
        nameof(Documents), typeof(FrameworkElement), typeof(PanelHost), new PropertyMetadata(null, (d, _) => ((PanelHost)d).ArrangeCards()));

    /// <summary>
    /// Gets or sets the element that shows the documents in the area the panels leave free.
    /// </summary>
    public FrameworkElement? Documents
    {
        get => (FrameworkElement?)GetValue(DocumentsProperty);
        set => SetValue(DocumentsProperty, value);
    }

    // Generate and remove cards through the platform's items host.
    private partial void SetPanelItems(MainViewModel? model) =>
        panelItems.ItemsSource = model?.Panels;

    // Observe pointer presses even when a child handles them.
    private void OnCardLoaded(object sender, RoutedEventArgs args)
    {
        if (sender is Border card)
        {
            card.Loaded -= OnCardLoaded;
            card.Tag = card.FindName("grip");
            card.AddHandler(PointerPressedEvent, new PointerEventHandler(OnPanelPressed), handledEventsToo: true);
        }
        ArrangeCards();
    }

    // Activate the panel when its content receives a pointer press.
    private void OnPanelPressed(object sender, PointerRoutedEventArgs args)
    {
        if (sender is FrameworkElement card && args.GetCurrentPoint(card).Properties.IsLeftButtonPressed)
        {
            OnPanelInput(card, args);
        }
    }

    // Activate the panel whose current item received focus or input.
    private void OnPanelInput(object sender, RoutedEventArgs args)
    {
        if (sender is FrameworkElement { DataContext: PanelViewModel panel })
        {
            ActivatePanel(panel);
        }
    }

    // Position generated item containers and reserve the docked document insets.
    private partial void ApplyLayout(RectangleF documents, SizeF surfaceSize)
    {
        foreach (var (panel, placement) in _placements)
        {
            if (panelItems.ContainerFromItem(panel) is not FrameworkElement container)
            {
                continue;
            }
            var bounds = placement.Bounds;
            Canvas.SetLeft(container, bounds.X);
            Canvas.SetTop(container, bounds.Y);
            container.Width = bounds.Width;
            container.Height = bounds.Height;
            ClipToBounds(container, bounds);
            var zIndex = placement.DockEdge == null ? placement.ZIndex : 0;
            if (Canvas.GetZIndex(container) != zIndex)
            {
                Canvas.SetZIndex(container, zIndex);
#if !WINDOWS
                // Uno caches hit-test order on the parent, but changing ZIndex invalidates only the changed element.
                // The items canvas has no siblings, so toggling its index refreshes that order without moving any cards.
                if (panelItems.ItemsPanelRoot is Canvas canvas)
                {
                    Canvas.SetZIndex(canvas, Canvas.GetZIndex(canvas) == 0 ? 1 : 0);
                }
#endif
            }
            if (VisualTreeHelper.GetChildrenCount(container) > 0 &&
                VisualTreeHelper.GetChild(container, 0) is Border { Tag: Border grip })
            {
                grip.HorizontalAlignment = placement.DockEdge == PanelDockEdge.Right ? HorizontalAlignment.Left : HorizontalAlignment.Right;
                grip.VerticalAlignment = placement.DockEdge == PanelDockEdge.Bottom ? VerticalAlignment.Top : VerticalAlignment.Bottom;
            }
        }
        if (Documents != null)
        {
            ClipToBounds(Documents, documents);
            Documents.Margin = new(documents.Left, documents.Top, surfaceSize.Width - documents.Right, surfaceSize.Height - documents.Bottom);
        }
    }

    // Keep content inside its assigned rectangle, including areas that shrink to zero.
    private static void ClipToBounds(FrameworkElement element, RectangleF bounds)
    {
        element.Visibility = bounds.IsEmpty ? Visibility.Collapsed : Visibility.Visible;
        if (element.Clip is not RectangleGeometry clip)
        {
            clip = new RectangleGeometry();
            element.Clip = clip;
        }
        clip.Rect = new Windows.Foundation.Rect(0, 0, bounds.Width, bounds.Height);
    }

    // Draw the docking targets only while a panel is moving.
    private partial void ShowDropTargets(bool visible) => dropTargets.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;

    // Capture the named header or grip against the item currently bound to it.
    private void OnDragPressed(object sender, PointerRoutedEventArgs args)
    {
        if (_dragPointer != null || sender is not FrameworkElement { DataContext: PanelViewModel panel } handle ||
            !_placements.TryGetValue(panel, out var placement) ||
            !args.GetCurrentPoint(this).Properties.IsLeftButtonPressed || !handle.CapturePointer(args.Pointer))
        {
            return;
        }
        _dragPointer = args.Pointer.PointerId;
        BeginDrag(panel, placement, ToPoint(args), resizing: handle.Name == "grip");
        args.Handled = true;
    }

    // Move the panel under its captured pointer.
    private void OnDragMoved(object sender, PointerRoutedEventArgs args)
    {
        if (_dragPointer == args.Pointer.PointerId)
        {
            ContinueDrag(ToPoint(args));
        }
    }

    // Commit the drop before releasing native capture.
    private void OnDragReleased(object sender, PointerRoutedEventArgs args)
    {
        if (_dragPointer == args.Pointer.PointerId && sender is UIElement handle)
        {
            _dragPointer = null;
            EndDrag(ToPoint(args));
            handle.ReleasePointerCapture(args.Pointer);
        }
    }

    // Cancel a drag interrupted by native input.
    private void OnDragCaptureLost(object sender, PointerRoutedEventArgs args)
    {
        if (_dragPointer == args.Pointer.PointerId)
        {
            _dragPointer = null;
            CancelDrag();
        }
    }

    // Read WinUI coordinates relative to the workspace.
    private PointF ToPoint(PointerRoutedEventArgs args)
    {
        var position = args.GetCurrentPoint(this).Position;
        return new((float)position.X, (float)position.Y);
    }
}
