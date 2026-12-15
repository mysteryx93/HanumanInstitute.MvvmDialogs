using System.Windows.Input;
using System.Windows.Media;
using MvvmDialogs.Samples.Workspace.Layout;
using MvvmDialogs.Samples.Workspace.ViewModels;
using PointF = System.Drawing.PointF;
using RectangleF = System.Drawing.RectangleF;
using SizeF = System.Drawing.SizeF;

namespace MvvmDialogs.Samples.Workspace.Controls;

public partial class PanelHost : UserControl
{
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
        PanelItems.ItemsSource = model?.Panels;

    // Place the new card once it joins the items host.
    private void OnCardLoaded(object sender, RoutedEventArgs args) => ArrangeCards();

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
            if (PanelItems.ItemContainerGenerator.ContainerFromItem(panel) is not FrameworkElement container)
            {
                continue;
            }
            var bounds = placement.Bounds;
            Canvas.SetLeft(container, bounds.X);
            Canvas.SetTop(container, bounds.Y);
            container.Width = bounds.Width;
            container.Height = bounds.Height;
            container.Visibility = bounds.IsEmpty ? Visibility.Collapsed : Visibility.Visible;
            Panel.SetZIndex(container, placement.DockEdge == null ? placement.ZIndex : 0);
            if (VisualTreeHelper.GetChildrenCount(container) > 0 &&
                VisualTreeHelper.GetChild(container, 0) is Border &&
                PanelItems.ItemTemplate.FindName("Grip", container) is Border grip)
            {
                grip.HorizontalAlignment = placement.DockEdge == PanelDockEdge.Right ? HorizontalAlignment.Left : HorizontalAlignment.Right;
                grip.VerticalAlignment = placement.DockEdge == PanelDockEdge.Bottom ? VerticalAlignment.Top : VerticalAlignment.Bottom;
            }
        }
        if (Documents != null)
        {
            Documents.Visibility = documents.IsEmpty ? Visibility.Collapsed : Visibility.Visible;
            Documents.Margin = new(documents.Left, documents.Top, surfaceSize.Width - documents.Right, surfaceSize.Height - documents.Bottom);
        }
    }

    // Draw the docking targets only while a panel is moving.
    private partial void ShowDropTargets(bool visible) => DropTargets.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;

    // Capture the named header or grip for the duration of a mouse drag.
    private void OnDragPressed(object sender, MouseButtonEventArgs args)
    {
        if (_dragging != null || sender is not FrameworkElement { DataContext: PanelViewModel panel } handle ||
            !_placements.TryGetValue(panel, out var placement) || !handle.CaptureMouse())
        {
            return;
        }
        BeginDrag(panel, placement, ToPoint(args.GetPosition(this)), resizing: handle.Name == "Grip");
        args.Handled = true;
    }

    // Move the panel while its drag handle owns capture.
    private void OnDragMoved(object sender, MouseEventArgs args)
    {
        if (sender is UIElement { IsMouseCaptured: true })
        {
            ContinueDrag(ToPoint(args.GetPosition(this)));
        }
    }

    // Commit the drop before releasing mouse capture.
    private void OnDragReleased(object sender, MouseButtonEventArgs args)
    {
        if (sender is UIElement { IsMouseCaptured: true } handle)
        {
            EndDrag(ToPoint(args.GetPosition(this)));
            handle.ReleaseMouseCapture();
        }
    }

    // Cancel a drag interrupted by native input.
    private void OnDragCaptureLost(object sender, MouseEventArgs args) => CancelDrag();

    // Convert WPF coordinates for the shared layout.
    private static PointF ToPoint(Point point) => new((float)point.X, (float)point.Y);
}
