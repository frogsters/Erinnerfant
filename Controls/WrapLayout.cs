using Microsoft.Maui.Layouts;

namespace Erinnerfant.Controls;

/// <summary>
/// Lays its children out side by side and wraps them onto the next line when the width runs out, like the former
/// <c>FlexLayout</c> with wrapping. Used instead of <c>FlexLayout</c>, which is not allowed in game pages
/// (docs/DESIGN.md 13.8, issue #136). With <see cref="CentersLines"/> every line is centred horizontally.
/// </summary>
public sealed class WrapLayout : Layout
{
    /// <summary>Identifies the <see cref="HorizontalSpacing"/> property.</summary>
    public static readonly BindableProperty HorizontalSpacingProperty = BindableProperty.Create(
        nameof(HorizontalSpacing), typeof(double), typeof(WrapLayout), 0d, propertyChanged: OnSpacingChanged);

    /// <summary>Identifies the <see cref="VerticalSpacing"/> property.</summary>
    public static readonly BindableProperty VerticalSpacingProperty = BindableProperty.Create(
        nameof(VerticalSpacing), typeof(double), typeof(WrapLayout), 0d, propertyChanged: OnSpacingChanged);

    /// <summary>Identifies the <see cref="CentersLines"/> property.</summary>
    public static readonly BindableProperty CentersLinesProperty = BindableProperty.Create(
        nameof(CentersLines), typeof(bool), typeof(WrapLayout), false, propertyChanged: OnSpacingChanged);

    /// <summary>Gets or sets the space between children in one line.</summary>
    public double HorizontalSpacing
    {
        get => (double)GetValue(HorizontalSpacingProperty);
        set => SetValue(HorizontalSpacingProperty, value);
    }

    /// <summary>Gets or sets the space between lines.</summary>
    public double VerticalSpacing
    {
        get => (double)GetValue(VerticalSpacingProperty);
        set => SetValue(VerticalSpacingProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the children of each line are centred.</summary>
    public bool CentersLines
    {
        get => (bool)GetValue(CentersLinesProperty);
        set => SetValue(CentersLinesProperty, value);
    }

    /// <inheritdoc />
    protected override ILayoutManager CreateLayoutManager() => new WrapLayoutManager(this);

    private static void OnSpacingChanged(BindableObject bindable, object? oldValue, object? newValue) =>
        ((WrapLayout)bindable).InvalidateMeasure();

    private sealed class WrapLayoutManager(WrapLayout layout) : ILayoutManager
    {
        public Size Measure(double widthConstraint, double heightConstraint)
        {
            var lines = ArrangeLines(widthConstraint, arrange: false, 0, 0);
            var width = double.IsInfinity(widthConstraint) ? lines.Width : Math.Min(lines.Width, widthConstraint);
            return new Size(width, lines.Height);
        }

        public Size ArrangeChildren(Rect bounds)
        {
            ArrangeLines(bounds.Width, arrange: true, bounds.X, bounds.Y);
            return bounds.Size;
        }

        private (double Width, double Height) ArrangeLines(double widthConstraint, bool arrange, double offsetX, double offsetY)
        {
            var available = double.IsInfinity(widthConstraint) ? double.MaxValue : widthConstraint;
            var lines = new List<List<(IView View, Size Size)>>();
            var current = new List<(IView View, Size Size)>();
            var lineWidth = 0d;

            foreach (var child in layout)
            {
                if (child.Visibility == Visibility.Collapsed)
                {
                    continue;
                }

                var size = child.Measure(available, double.PositiveInfinity);
                var needed = current.Count == 0 ? size.Width : lineWidth + layout.HorizontalSpacing + size.Width;
                if (current.Count > 0 && needed > available)
                {
                    lines.Add(current);
                    current = [];
                    needed = size.Width;
                }

                current.Add((child, size));
                lineWidth = needed;
            }

            if (current.Count > 0)
            {
                lines.Add(current);
            }

            var y = offsetY;
            var maxWidth = 0d;
            foreach (var line in lines)
            {
                var width = line.Sum(c => c.Size.Width) + (layout.HorizontalSpacing * (line.Count - 1));
                var height = line.Max(c => c.Size.Height);
                maxWidth = Math.Max(maxWidth, width);
                var x = offsetX + (layout.CentersLines && available < double.MaxValue ? Math.Max(0, (available - width) / 2) : 0);
                foreach (var (view, size) in line)
                {
                    if (arrange)
                    {
                        view.Arrange(new Rect(x, y, size.Width, height));
                    }

                    x += size.Width + layout.HorizontalSpacing;
                }

                y += height + layout.VerticalSpacing;
            }

            var totalHeight = lines.Count == 0 ? 0 : y - offsetY - layout.VerticalSpacing;
            return (maxWidth, totalHeight);
        }
    }
}
