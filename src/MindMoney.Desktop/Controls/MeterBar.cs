using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace MindMoney.Desktop.Controls;

/// <summary>A slim rounded meter that animates to its target percentage.</summary>
public sealed class MeterBar : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(double),
        typeof(MeterBar),
        new PropertyMetadata(0d, OnValueChanged));

    public static readonly DependencyProperty TrackBrushProperty = DependencyProperty.Register(
        nameof(TrackBrush),
        typeof(Brush),
        typeof(MeterBar),
        new FrameworkPropertyMetadata(Brushes.Transparent, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FillBrushProperty = DependencyProperty.Register(
        nameof(FillBrush),
        typeof(Brush),
        typeof(MeterBar),
        new FrameworkPropertyMetadata(Brushes.SeaGreen, FrameworkPropertyMetadataOptions.AffectsRender));

    private static readonly DependencyProperty AnimatedValueProperty = DependencyProperty.Register(
        nameof(AnimatedValue),
        typeof(double),
        typeof(MeterBar),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public Brush TrackBrush
    {
        get => (Brush)GetValue(TrackBrushProperty);
        set => SetValue(TrackBrushProperty, value);
    }

    public Brush FillBrush
    {
        get => (Brush)GetValue(FillBrushProperty);
        set => SetValue(FillBrushProperty, value);
    }

    private double AnimatedValue
    {
        get => (double)GetValue(AnimatedValueProperty);
        set => SetValue(AnimatedValueProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        var height = Math.Max(0, ActualHeight);
        var width = Math.Max(0, ActualWidth);
        if (height <= 0 || width <= 0)
        {
            return;
        }

        var radius = height / 2;
        dc.DrawRoundedRectangle(TrackBrush, null, new Rect(0, 0, width, height), radius, radius);

        var percent = Math.Clamp(AnimatedValue, 0, 100);
        if (percent <= 0)
        {
            return;
        }

        var fillWidth = width * (percent / 100d);
        dc.DrawRoundedRectangle(
            FillBrush,
            null,
            new Rect(0, 0, Math.Max(height * 0.9, fillWidth), height),
            radius,
            radius);
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var bar = (MeterBar)d;
        var target = Math.Clamp((double)e.NewValue, 0, 100);
        var from = bar.AnimatedValue;

        var animation = new DoubleAnimation
        {
            From = from,
            To = target,
            Duration = TimeSpan.FromMilliseconds(680),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.HoldEnd
        };

        bar.BeginAnimation(AnimatedValueProperty, animation);
    }
}
