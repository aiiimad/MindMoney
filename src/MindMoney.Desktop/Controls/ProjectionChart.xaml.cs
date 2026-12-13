using System.Windows;
using System.Windows.Controls;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using MindMoney.Application;
using MindMoney.Desktop.Services;
using SkiaSharp;

namespace MindMoney.Desktop.Controls;

public partial class ProjectionChart : UserControl
{
    public static readonly DependencyProperty PointsProperty = DependencyProperty.Register(
        nameof(Points),
        typeof(IReadOnlyList<ProjectionPoint>),
        typeof(ProjectionChart),
        new PropertyMetadata(null, OnPointsChanged));

    private bool _subscribed;

    public ProjectionChart()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public IReadOnlyList<ProjectionPoint>? Points
    {
        get => (IReadOnlyList<ProjectionPoint>?)GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_subscribed)
        {
            ThemeHub.Changed += OnThemeChanged;
            _subscribed = true;
        }

        Rebuild();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_subscribed)
        {
            ThemeHub.Changed -= OnThemeChanged;
            _subscribed = false;
        }
    }

    private void OnThemeChanged(object? sender, EventArgs e) => Dispatcher.Invoke(Rebuild);

    private static void OnPointsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((ProjectionChart)d).Rebuild();

    private void Rebuild()
    {
        var points = Points ?? Array.Empty<ProjectionPoint>();
        var hasValues = points.Count > 1;
        EmptyText.Visibility = hasValues ? Visibility.Collapsed : Visibility.Visible;

        Chart.Series = new ISeries[]
        {
            new LineSeries<double>
            {
                Name = "Current path",
                Values = points.Select(p => (double)p.Baseline).ToArray(),
                Stroke = new SolidColorPaint(ThemePalette.Muted) { StrokeThickness = 2 },
                Fill = null,
                GeometrySize = 0,
                LineSmoothness = 0.65
            },
            new LineSeries<double>
            {
                Name = "With this plan",
                Values = points.Select(p => (double)p.Scenario).ToArray(),
                Stroke = new SolidColorPaint(ThemePalette.Accent) { StrokeThickness = 3 },
                Fill = null,
                GeometrySize = 0,
                LineSmoothness = 0.65
            }
        };

        Chart.XAxes = new Axis[]
        {
            new()
            {
                Labels = points.Select(p => p.Label).ToArray(),
                LabelsPaint = new SolidColorPaint(ThemePalette.Label),
                SeparatorsPaint = null,
                TextSize = 11
            }
        };

        Chart.YAxes = new Axis[]
        {
            new()
            {
                Labeler = value => value.ToString("N0", System.Globalization.CultureInfo.InvariantCulture),
                LabelsPaint = new SolidColorPaint(ThemePalette.Label),
                SeparatorsPaint = new SolidColorPaint(ThemePalette.Grid) { StrokeThickness = 1 },
                TextSize = 11
            }
        };

        Chart.AnimationsSpeed = TimeSpan.FromMilliseconds(650);
    }
}
