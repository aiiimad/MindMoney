using System.Windows;
using System.Windows.Input;
using MindMoney.Application.ViewModels;

namespace MindMoney.Desktop;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        StateChanged += OnStateChanged;
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        MaxHeight = WindowState == WindowState.Maximized
            ? SystemParameters.MaximizedPrimaryScreenHeight
            : double.PositiveInfinity;
    }

    private void OnTitleBarMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleMaximise();
            return;
        }

        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void OnMinimise(object sender, RoutedEventArgs e)
        => WindowState = WindowState.Minimized;

    private void OnMaximise(object sender, RoutedEventArgs e)
        => ToggleMaximise();

    private void ToggleMaximise()
        => WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
