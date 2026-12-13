using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using MindMoney.Core.Analytics;

namespace MindMoney.Desktop.Controls;

/// <summary>
/// Lightweight animated donut chart painted with WPF geometry. Slice colours come from
/// category data, so the chart keeps working in both themes without a chart-template fight.
/// </summary>
public sealed class DonutChart : FrameworkElement
{
    private static readonly Dictionary<string, Brush> BrushCache = new(StringComparer.OrdinalIgnoreCase);

    public static readonly DependencyProperty SlicesProperty = DependencyProperty.Register(
        nameof(Slices),
        typeof(IReadOnlyList<CategorySlice>),
        typeof(DonutChart),
        new PropertyMetadata(null, OnSlicesChanged));

    public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(
        nameof(Thickness),
        typeof(double),
        typeof(DonutChart),
        new FrameworkPropertyMetadata(20d, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty TrackBrushProperty = DependencyProperty.Register(
        nameof(TrackBrush),
        typeof(Brush),
        typeof(DonutChart),
        new FrameworkPropertyMetadata(Brushes.Gainsboro, FrameworkPropertyMetadataOptions.AffectsRender));

    private static readonly DependencyProperty RevealProperty = DependencyProperty.Register(
        nameof(Reveal),
        typeof(double),
        typeof(DonutChart),
        new FrameworkPropertyMetadata(1d, FrameworkPropertyMetadataOptions.AffectsRender));

    public IReadOnlyList<CategorySlice>? Slices
    {
        get => (IReadOnlyList<CategorySlice>?)GetValue(SlicesProperty);
        set => SetValue(SlicesProperty, value);
    }

    public double Thickness
    {
        get => (double)GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }

    public Brush TrackBrush
    {
        get => (Brush)GetValue(TrackBrushProperty);
        set => SetValue(TrackBrushProperty, value);
    }

    private double Reveal
    {
        get => (double)GetValue(RevealProperty);
        set => SetValue(RevealProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        var size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 0)
        {
            return;
        }

        var thickness = Math.Min(Thickness, size / 3);
        var radius = (size - thickness) / 2;
        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        var trackPen = new Pen(TrackBrush, thickness);
        dc.DrawEllipse(null, trackPen, center, radius, radius);

        var slices = Slices;
        if (slices is null || slices.Count == 0)
        {
            return;
        }

        var total = slices.Sum(s => Math.Max(0, s.Amount));
        if (total <= 0)
        {
            return;
        }

        var startAngle = -90d;
        var reveal = Math.Clamp(Reveal, 0, 1);
        const double GapDegrees = 2.2;

        foreach (var slice in slices)
        {
            if (slice.Amount <= 0)
            {
                continue;
            }

            var sweep = (double)(slice.Amount / total) * 360d * reveal;
            if (sweep <= 0.5)
            {
                continue;
            }

            var drawnSweep = Math.Max(0.8, sweep - GapDegrees);
            var brush = ResolveBrush(slice.Color);

            var pen = new Pen(brush, thickness)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };

            if (drawnSweep >= 359.2)
            {
                dc.DrawEllipse(null, pen, center, radius, radius);
            }
            else
            {
                var geometry = CreateArc(center, radius, startAngle, drawnSweep);
                dc.DrawGeometry(null, pen, geometry);
            }

            startAngle += sweep;
        }
    }

    private static StreamGeometry CreateArc(Point center, double radius, double startAngleDegrees, double sweepDegrees)
    {
        static Point PointAt(Point center, double radius, double angleDegrees)
        {
            var radians = Math.PI / 180 * (angleDegrees - 90);
            return new Point(
                center.X + (radius * Math.Cos(radians)),
                center.Y + (radius * Math.Sin(radians)));
        }

        var start = PointAt(center, radius, startAngleDegrees);
        var end = PointAt(center, radius, startAngleDegrees + sweepDegrees);

        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(start, false, false);
            context.ArcTo(
                end,
                new Size(radius, radius),
                0,
                sweepDegrees > 180,
                SweepDirection.Clockwise,
                true,
                false);
        }

        geometry.Freeze();
        return geometry;
    }

    private static Brush ResolveBrush(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            return Brushes.SlateGray;
        }

        lock (BrushCache)
        {
            if (BrushCache.TryGetValue(hex, out var cached))
            {
                return cached;
            }
        }

        Brush brush;
        try
        {
            brush = (Brush)new BrushConverter().ConvertFromString(hex)!;
            brush.Freeze();
        }
        catch
        {
            brush = Brushes.SlateGray;
        }

        lock (BrushCache)
        {
            BrushCache[hex] = brush;
        }

        return brush;
    }

    private static void OnSlicesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var chart = (DonutChart)d;
        var animation = new DoubleAnimation
        {
            From = 0,
            To = 1,
            Duration = TimeSpan.FromMilliseconds(720),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.HoldEnd
        };

        chart.Reveal = 0;
        chart.BeginAnimation(RevealProperty, animation);
    }
}
