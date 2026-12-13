using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindMoney.Application.Common;
using MindMoney.Application.Services;
using MindMoney.Core.Contracts;

namespace MindMoney.Application.ViewModels;

public enum AppPage
{
    Dashboard,
    Transactions,
    Accounts,
    Budgets,
    Goals,
    Simulator,
    Assistant,
    Reports,
    Settings
}

public sealed partial class MainViewModel : ObservableObject
{
    private readonly Dictionary<AppPage, PageViewModel> _pages;
    private readonly TransactionsViewModel _transactions;
    private readonly IAuthenticationService _authentication;
    private readonly IThemeService _theme;
    private readonly IUserSession _session;
    private int _toastVersion;

    public MainViewModel(
        DashboardViewModel dashboard,
        TransactionsViewModel transactions,
        AccountsViewModel accounts,
        BudgetsViewModel budgets,
        GoalsViewModel goals,
        SimulatorViewModel simulator,
        AssistantViewModel assistant,
        ReportsViewModel reports,
        SettingsViewModel settings,
        IAuthenticationService authentication,
        IThemeService theme,
        IToastService toast,
        IUserSession session)
    {
        _transactions = transactions;
        _authentication = authentication;
        _theme = theme;
        _session = session;

        _pages = new Dictionary<AppPage, PageViewModel>
        {
            [AppPage.Dashboard] = dashboard,
            [AppPage.Transactions] = transactions,
            [AppPage.Accounts] = accounts,
            [AppPage.Budgets] = budgets,
            [AppPage.Goals] = goals,
            [AppPage.Simulator] = simulator,
            [AppPage.Assistant] = assistant,
            [AppPage.Reports] = reports,
            [AppPage.Settings] = settings
        };

        CurrentPage = dashboard;
        toast.Shown += OnToastShown;
        theme.ThemeChanged += OnThemeChanged;

        NavigateCommand = new AsyncRelayCommand<string>(NavigateAsync);
        QuickAddCommand = new AsyncRelayCommand(QuickAddAsync);
        ToggleThemeCommand = new RelayCommand(() => _theme.Toggle());
        LogoutCommand = new AsyncRelayCommand(LogoutAsync);

        TodayText = DateTime.Now.ToString("dddd, d MMMM", CultureInfo.GetCultureInfo("en-US"));
        Greeting = DateTime.Now.Hour switch
        {
            < 12 => "Good morning",
            < 18 => "Good afternoon",
            _ => "Good evening"
        };
    }

    public event EventHandler? LogoutRequested;

    [ObservableProperty]
    private PageViewModel? _currentPage;

    [ObservableProperty]
    private AppPage _selectedPage = AppPage.Dashboard;

    [ObservableProperty]
    private string _pageTitle = "Dashboard";

    [ObservableProperty]
    private string _pageSubtitle = "Your money, clearly explained";

    [ObservableProperty]
    private string _todayText = string.Empty;

    [ObservableProperty]
    private string _greeting = string.Empty;

    [ObservableProperty]
    private bool _isToastVisible;

    [ObservableProperty]
    private string _toastTitle = string.Empty;

    [ObservableProperty]
    private string _toastMessage = string.Empty;

    [ObservableProperty]
    private ToastKind _toastKind = ToastKind.Success;

    public string UserDisplayName => _session.CurrentUser?.DisplayName ?? "Friend";
    public string Username => _session.CurrentUser?.Username ?? string.Empty;
    public string UserInitial => UserDisplayName.Length > 0
        ? UserDisplayName[..1].ToUpperInvariant()
        : "M";
    public string UserSinceText => _session.CurrentUser is null
        ? string.Empty
        : $"Local profile · since {_session.CurrentUser.CreatedAt.ToLocalTime():MMM yyyy}";
    public bool IsDarkTheme => _theme.Current == AppTheme.Dark;
    public string ThemeGlyph => IsDarkTheme ? "☀" : "☾";
    public string ThemeLabel => IsDarkTheme ? "Light mode" : "Dark mode";
    public string ToastGlyph => ToastKind switch
    {
        ToastKind.Error => "×",
        ToastKind.Warning => "!",
        _ => "✓"
    };

    public IAsyncRelayCommand<string> NavigateCommand { get; }
    public IAsyncRelayCommand QuickAddCommand { get; }
    public IRelayCommand ToggleThemeCommand { get; }
    public IAsyncRelayCommand LogoutCommand { get; }

    public async Task InitializeAsync()
    {
        OnPropertyChanged(nameof(UserDisplayName));
        OnPropertyChanged(nameof(Username));
        OnPropertyChanged(nameof(UserInitial));
        OnPropertyChanged(nameof(UserSinceText));

        await NavigateAsync(nameof(AppPage.Dashboard));
    }

    private async Task NavigateAsync(string? name)
    {
        if (!Enum.TryParse<AppPage>(name, ignoreCase: true, out var page))
        {
            page = AppPage.Dashboard;
        }

        SelectedPage = page;
        (PageTitle, PageSubtitle) = page switch
        {
            AppPage.Dashboard => ("Dashboard", "Your complete financial picture"),
            AppPage.Transactions => ("Transactions", "Every movement, searchable and editable"),
            AppPage.Accounts => ("Accounts", "Balances and where your money lives"),
            AppPage.Budgets => ("Budgets", "Limits, progress and history"),
            AppPage.Goals => ("Savings goals", "Fund the things that matter"),
            AppPage.Simulator => ("What-if simulator", "Test decisions before you make them"),
            AppPage.Assistant => ("Financial assistant", "Answers from your own data"),
            AppPage.Reports => ("Reports", "Monthly and annual clarity, ready to export"),
            AppPage.Settings => ("Settings", "Profile, appearance and local data"),
            _ => ("Dashboard", "Your complete financial picture")
        };

        if (_pages.TryGetValue(page, out var pageViewModel))
        {
            CurrentPage = pageViewModel;
            await pageViewModel.LoadAsync();
        }
    }

    private async Task QuickAddAsync()
    {
        await NavigateAsync(nameof(AppPage.Transactions));
        _transactions.BeginNew();
    }

    private async Task LogoutAsync()
    {
        await _authentication.LogoutAsync();
        LogoutRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(IsDarkTheme));
        OnPropertyChanged(nameof(ThemeGlyph));
        OnPropertyChanged(nameof(ThemeLabel));
    }

    private async void OnToastShown(object? sender, ToastMessage message)
    {
        ToastTitle = message.Title;
        ToastMessage = message.Message;
        ToastKind = message.Kind;
        OnPropertyChanged(nameof(ToastGlyph));
        IsToastVisible = true;

        var version = ++_toastVersion;
        await Task.Delay(4600);
        if (version == _toastVersion)
        {
            IsToastVisible = false;
        }
    }
}
