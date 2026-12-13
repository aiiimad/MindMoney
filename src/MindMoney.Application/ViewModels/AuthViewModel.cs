using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindMoney.Application.Services;
using MindMoney.Core.Contracts;

namespace MindMoney.Application.ViewModels;

public sealed partial class AuthViewModel(
    IAuthenticationService authentication,
    IThemeService theme) : ObservableObject
{
    public event EventHandler? Authenticated;

    [ObservableProperty]
    private bool _isRegisterMode;

    [ObservableProperty]
    private bool _hasUsers = true;

    [ObservableProperty]
    private bool _hasLegacyData;

    [ObservableProperty]
    private string _username = string.Empty;

    [ObservableProperty]
    private string _displayName = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private string _confirmPassword = string.Empty;

    [ObservableProperty]
    private bool _includeDemoData = true;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    public string ThemeGlyph => theme.Current == AppTheme.Dark ? "☀" : "☾";
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool IsLoginMode => !IsRegisterMode;
    public string ModeEyebrow => IsRegisterMode ? "Create your local profile" : "Welcome back";
    public string ModeTitle => IsRegisterMode ? "Start your money story." : "Sign in to MindMoney.";
    public string ModeSubtitle => IsRegisterMode
        ? "One profile, private data on this computer. No cloud account required."
        : "Your dashboard, budgets and goals are waiting — still fully local.";
    public string SubmitLabel => IsRegisterMode ? "Create account" : "Sign in";
    public string SwitchText => IsRegisterMode ? "Already have a profile?" : "First time here?";
    public string SwitchAction => IsRegisterMode ? "Sign in instead" : "Create an account";
    public string LegacyMessage => HasLegacyData
        ? "Existing MindMoney data was found on this computer. The first profile created will adopt it, so nothing is lost."
        : string.Empty;
    public bool ShowLegacyMessage => HasLegacyData;
    public string FirstRunHint => !HasUsers
        ? "This is the first profile on this computer."
        : string.Empty;
    public bool ShowFirstRunHint => !HasUsers;

    public async Task InitializeAsync()
    {
        try
        {
            IsBusy = true;
            HasUsers = await authentication.AnyUsersAsync();
            HasLegacyData = await authentication.HasLegacyDataAsync();
            IsRegisterMode = !HasUsers;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void ToggleMode()
    {
        IsRegisterMode = !IsRegisterMode;
        ErrorMessage = string.Empty;
        Password = string.Empty;
        ConfirmPassword = string.Empty;
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        theme.Toggle();
        OnPropertyChanged(nameof(ThemeGlyph));
    }

    [RelayCommand]
    private async Task SubmitAsync()
    {
        ErrorMessage = string.Empty;
        StatusMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(Username))
        {
            ErrorMessage = "Enter your username.";
            return;
        }

        if (string.IsNullOrEmpty(Password))
        {
            ErrorMessage = "Enter your password.";
            return;
        }

        IsBusy = true;
        try
        {
            AuthenticationResult result;
            if (IsRegisterMode)
            {
                if (Password != ConfirmPassword)
                {
                    ErrorMessage = "The passwords do not match.";
                    return;
                }

                result = await authentication.RegisterAsync(new RegistrationRequest(
                    Username,
                    DisplayName,
                    Password,
                    IncludeDemoData));
            }
            else
            {
                result = await authentication.LoginAsync(Username, Password);
            }

            if (!result.Success)
            {
                ErrorMessage = result.Error ?? "Authentication failed.";
                return;
            }

            Password = string.Empty;
            ConfirmPassword = string.Empty;
            StatusMessage = IsRegisterMode ? "Profile created. Opening your dashboard…" : "Signed in. Opening your dashboard…";
            Authenticated?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnIsRegisterModeChanged(bool value)
    {
        OnPropertyChanged(nameof(IsLoginMode));
        OnPropertyChanged(nameof(ModeEyebrow));
        OnPropertyChanged(nameof(ModeTitle));
        OnPropertyChanged(nameof(ModeSubtitle));
        OnPropertyChanged(nameof(SubmitLabel));
        OnPropertyChanged(nameof(SwitchText));
        OnPropertyChanged(nameof(SwitchAction));
    }

    partial void OnErrorMessageChanged(string value) => OnPropertyChanged(nameof(HasError));

    partial void OnHasUsersChanged(bool value)
    {
        OnPropertyChanged(nameof(FirstRunHint));
        OnPropertyChanged(nameof(ShowFirstRunHint));
    }

    partial void OnHasLegacyDataChanged(bool value)
    {
        OnPropertyChanged(nameof(LegacyMessage));
        OnPropertyChanged(nameof(ShowLegacyMessage));
    }

    public void NotifyThemeChanged() => OnPropertyChanged(nameof(ThemeGlyph));
}
