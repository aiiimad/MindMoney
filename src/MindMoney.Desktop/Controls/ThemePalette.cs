using System.Windows;
using System.Windows.Media;
using SkiaSharp;

namespace MindMoney.Desktop.Controls;

internal static class ThemePalette
{
    public static SKColor Get(string key, SKColor fallback)
    {
        if (System.Windows.Application.Current?.TryFindResource(key) is SolidColorBrush brush)
        {
            return new SKColor(brush.Color.R, brush.Color.G, brush.Color.B, brush.Color.A);
        }

        return fallback;
    }

    public static SKColor Income => Get("ChartIncomeBrush", new SKColor(5, 150, 105));
    public static SKColor Expense => Get("ChartExpenseBrush", new SKColor(225, 29, 72));
    public static SKColor Grid => Get("ChartGridBrush", new SKColor(230, 235, 231));
    public static SKColor Label => Get("ChartLabelBrush", new SKColor(117, 129, 122));
    public static SKColor Accent => Get("AccentBrush", new SKColor(5, 150, 105));
    public static SKColor Info => Get("InfoBrush", new SKColor(2, 132, 199));
    public static SKColor Muted => Get("TextMutedBrush", new SKColor(133, 145, 139));
    public static SKColor TipBackground => Get("ChartTipBackgroundBrush", SKColors.White);
}
