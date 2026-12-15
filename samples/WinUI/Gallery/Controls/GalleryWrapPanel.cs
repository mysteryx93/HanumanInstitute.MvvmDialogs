using Windows.Foundation;
using Microsoft.UI.Xaml.Controls;

namespace MvvmDialogs.Samples.Controls;

/// <summary>
/// Arranges the gallery's buttons in rows that wrap to the available width.
/// </summary>
public partial class GalleryWrapPanel : Panel
{
    protected override Size MeasureOverride(Size availableSize) => LayoutRows(availableSize.Width, arrange: false);

    protected override Size ArrangeOverride(Size finalSize)
    {
        LayoutRows(finalSize.Width, arrange: true);
        return finalSize;
    }

    // Use the same wrapping rule in both layout passes.
    private Size LayoutRows(double width, bool arrange)
    {
        double x = 0;
        double y = 0;
        double rowHeight = 0;
        double widest = 0;
        foreach (var child in Children)
        {
            if (!arrange)
            {
                child.Measure(new Size(width, double.PositiveInfinity));
            }
            var size = child.DesiredSize;
            var childWidth = Math.Min(size.Width, width);
            if (x > 0 && x + childWidth > width)
            {
                y += rowHeight;
                x = 0;
                rowHeight = 0;
            }
            if (arrange)
            {
                child.Arrange(new Rect(x, y, childWidth, size.Height));
            }
            x += childWidth;
            rowHeight = Math.Max(rowHeight, size.Height);
            widest = Math.Max(widest, x);
        }
        return new Size(widest, y + rowHeight);
    }
}
