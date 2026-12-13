using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using MindMoney.Core.Analytics;
using MindMoney.Desktop.Services;
using SkiaSharp;

namespace MindMoney.Desktop.Controls;

public partial class TrendChart : UserControl
{
    public static readonly DependencyProperty PointsProperty = DependencyProperty.Register(
        nameof(Points),
        typeof(IReadOnlyList<MonthlyPoint>),
        typeof(TrendChart),
        new PropertyMetadata(null, OnPointsChanged));

    private bool _subscribed;

    public TrendChart()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public IReadOnlyList<MonthlyPoint>? Points
    {
        get => (IReadOnlyList<MonthlyPoint>?)GetValue(PointsProperty);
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
        => ((TrendChart)d).Rebuild();

    private void Rebuild()
    {
        var points = Points ?? Array.Empty<MonthlyPoint>();
        var hasValues = points.Any(p => p.Income > 0 || p.Expense > 0);
        EmptyText.Visibility = hasValues ? Visibility.Collapsed : Visibility.Visible;

        var labels = points
            .Select(p => p.Month.ToString("MMM", CultureInfo.GetCultureInfo("en-US")))
            .ToArray();

        Chart.Series = new ISeries[]
        {
            new ColumnSeries<double>
            {
                Name = "Income",
                Values = points.Select(p => (double)p.Income).ToArray(),
                Fill = new SolidColorPaint(ThemePalette.Income),
                Stroke = null,
                MaxBarWidth = 17
            },
            new ColumnSeries<double>
            {
                Name = "Expenses",
                Values = points.Select(p => (double)p.Expense).ToArray(),
                Fill = new SolidColorPaint(ThemePalette.Expense),
                Stroke = null,
                MaxBarWidth = 17
            }
        };

        Chart.XAxes = new Axis[]
        {
            new()
            {
                Labels = labels,
                LabelsPaint = new SolidColorPaint(ThemePalette.Label),
                SeparatorsPaint = null,
                TextSize = 11
            }
        };

        Chart.YAxes = new Axis[]
        {
            new()
            {
                Labeler = value => value.ToString("N0", CultureInfo.InvariantCulture),
                LabelsPaint = new SolidColorPaint(ThemePalette.Label),
                SeparatorsPaint = new SolidColorPaint(ThemePalette.Grid) { StrokeThickness = 1 },
                TextSize = 11,
                MinLimit = 0
            }
        };

        Chart.AnimationsSpeed = TimeSpan.FromMilliseconds(650);
    }
}
