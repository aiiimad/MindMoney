using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using MindMoney.Application.ViewModels;

namespace MindMoney.Desktop.Views;

public partial class AuthWindow : Window
{
    private readonly AuthViewModel _viewModel;
    private bool _syncing;

    public AuthWindow(AuthViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;

        viewModel.Authenticated += OnAuthenticated;
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    public event EventHandler? Authenticated;

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await _viewModel.InitializeAsync();
        UpdateFocus();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _viewModel.Authenticated -= OnAuthenticated;
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
    }

    private void OnAuthenticated(object? sender, EventArgs e)
        => Authenticated?.Invoke(this, EventArgs.Empty);

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_syncing)
        {
            return;
        }

        if (e.PropertyName == nameof(AuthViewModel.Password) && PasswordInput.Password != _viewModel.Password)
        {
            _syncing = true;
            PasswordInput.Password = _viewModel.Password;
            _syncing = false;
        }

        if (e.PropertyName == nameof(AuthViewModel.ConfirmPassword) && ConfirmInput.Password != _viewModel.ConfirmPassword)
        {
            _syncing = true;
            ConfirmInput.Password = _viewModel.ConfirmPassword;
            _syncing = false;
        }

        if (e.PropertyName == nameof(AuthViewModel.IsRegisterMode))
        {
            _syncing = true;
            PasswordInput.Clear();
            ConfirmInput.Clear();
            _syncing = false;
            UpdateFocus();
        }
    }

    private void UpdateFocus()
    {
        if (_viewModel.IsRegisterMode)
        {
            UsernameInput.Focus();
        }
        else
        {
            LoginUsernameInput.Focus();
        }
    }

    private void OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (!_syncing)
        {
            _viewModel.Password = PasswordInput.Password;
        }
    }

    private void OnConfirmChanged(object sender, RoutedEventArgs e)
    {
        if (!_syncing)
        {
            _viewModel.ConfirmPassword = ConfirmInput.Password;
        }
    }

    private void OnTitleBarDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void OnMinimise(object sender, RoutedEventArgs e)
        => WindowState = WindowState.Minimized;

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    private void OnWindowKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
        }
    }
}
