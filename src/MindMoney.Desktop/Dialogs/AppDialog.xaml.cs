using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace MindMoney.Desktop.Dialogs;

public enum AppDialogKind
{
    Question,
    Info,
    Success,
    Error
}

public partial class AppDialog : Window
{
    private bool _result;

    private AppDialog()
    {
        InitializeComponent();
    }

    public static bool Confirm(string title, string message)
    {
        var dialog = Create(title, message, AppDialogKind.Question);
        dialog.PrimaryButton.Content = "Confirm";
        dialog.SecondaryButton.Content = "Cancel";
        dialog.SecondaryButton.Visibility = Visibility.Visible;
        dialog.ShowDialog();
        return dialog._result;
    }

    public static void Info(string title, string message, AppDialogKind kind)
    {
        var dialog = Create(title, message, kind);
        dialog.PrimaryButton.Content = "Got it";
        dialog.SecondaryButton.Visibility = Visibility.Collapsed;
        dialog.ShowDialog();
    }

    private static AppDialog Create(string title, string message, AppDialogKind kind)
    {
        var dialog = new AppDialog();
        if (System.Windows.Application.Current.MainWindow is { IsVisible: true } owner && owner != dialog)
        {
            dialog.Owner = owner;
        }

        dialog.TitleText.Text = title;
        dialog.MessageText.Text = message;

        (dialog.IconGlyph.Text, dialog.EyebrowText.Text) = kind switch
        {
            AppDialogKind.Question => ("?", "Please review"),
            AppDialogKind.Success => ("✓", "All done"),
            AppDialogKind.Error => ("!", "Something went wrong"),
            _ => ("i", "A quick note")
        };

        var (backgroundKey, foregroundKey) = kind switch
        {
            AppDialogKind.Error => ("NegativeSoftBrush", "NegativeBrush"),
            AppDialogKind.Question => ("WarningSoftBrush", "WarningBrush"),
            AppDialogKind.Success => ("PositiveSoftBrush", "PositiveBrush"),
            _ => ("AccentSoftBrush", "AccentBrush")
        };

        if (System.Windows.Application.Current.TryFindResource(backgroundKey) is Brush background)
        {
            dialog.IconBadge.Background = background;
        }

        if (System.Windows.Application.Current.TryFindResource(foregroundKey) is Brush foreground)
        {
            dialog.IconGlyph.Foreground = foreground;
        }

        return dialog;
    }

    private void OnPrimary(object sender, RoutedEventArgs e)
    {
        _result = true;
        Close();
    }

    private void OnSecondary(object sender, RoutedEventArgs e)
    {
        _result = false;
        Close();
    }

    private void OnDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            _result = false;
            Close();
        }
    }
}
