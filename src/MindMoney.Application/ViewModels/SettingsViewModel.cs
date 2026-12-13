using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindMoney.Application.Common;
using MindMoney.Application.Services;
using MindMoney.Core.Contracts;

namespace MindMoney.Application.ViewModels;

public sealed partial class SettingsViewModel : PageViewModel
{
    private readonly IFinanceRepository _repository;
    private readonly IDialogService _dialogs;
    private readonly IAppInfo _appInfo;
    private readonly IThemeService _theme;
    private readonly IMaintenanceService _maintenance;
    private readonly IExportService _export;
    private readonly IToastService _toast;
    private readonly IUserSession _session;

    public SettingsViewModel(
        IFinanceRepository repository,
        IDialogService dialogs,
        IAppInfo appInfo,
        IThemeService theme,
        IMaintenanceService maintenance,
        IExportService export,
        IToastService toast,
        IUserSession session)
    {
        _repository = repository;
        _dialogs = dialogs;
        _appInfo = appInfo;
        _theme = theme;
        _maintenance = maintenance;
        _export = export;
        _toast = toast;
        _session = session;

        DatabasePath = appInfo.DatabasePath;
        DataFolder = Path.GetDirectoryName(appInfo.DatabasePath) ?? string.Empty;
        VersionText = $"Version {appInfo.AppVersion}";
        theme.ThemeChanged += OnThemeChanged;
        RefreshStorageInfo();
        UpdateThemeProperties();
    }

    [ObservableProperty]
    private string _databasePath;

    [ObservableProperty]
    private string _dataFolder;

    [ObservableProperty]
    private string _versionText = string.Empty;

    [ObservableProperty]
    private string _databaseSizeText = string.Empty;

    [ObservableProperty]
    private string _accountCountText = "—";

    [ObservableProperty]
    private string _transactionCountText = "—";

    [ObservableProperty]
    private string _goalCountText = "—";

    [ObservableProperty]
    private string _budgetCountText = "—";

    [ObservableProperty]
    private string _dataSummaryText = string.Empty;

    [ObservableProperty]
    private string _backupPathText = string.Empty;

    [ObservableProperty]
    private string _lastBackupText = "No backup created in this session";

    [ObservableProperty]
    private bool _isDarkTheme;

    [ObservableProperty]
    private string _themeDescription = string.Empty;

    [ObservableProperty]
    private bool _isWorking;

    public string UserDisplayName => _session.CurrentUser?.DisplayName ?? "Local user";
    public string Username => _session.CurrentUser?.Username ?? string.Empty;
    public string UserInitial => UserDisplayName.Length > 0 ? UserDisplayName[..1].ToUpperInvariant() : "M";
    public string UserSinceText => _session.CurrentUser is null
        ? string.Empty
        : $"Member since {_session.CurrentUser.CreatedAt.ToLocalTime():dd MMM yyyy}";
    public string AppVersion => _appInfo.AppVersion;

    public override async Task LoadAsync()
    {
        ErrorMessage = string.Empty;
        IsBusy = true;

        try
        {
            var accountsTask = _repository.GetAccountsAsync();
            var transactionsTask = _repository.GetTransactionsAsync();
            var goalsTask = _repository.GetGoalsAsync();
            var budgetsTask = _repository.GetBudgetsAsync(new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1));

            await Task.WhenAll(accountsTask, transactionsTask, goalsTask, budgetsTask);

            var accounts = await accountsTask;
            var transactions = await transactionsTask;
            var goals = await goalsTask;
            var budgets = await budgetsTask;

            AccountCountText = accounts.Count.ToString();
            TransactionCountText = transactions.Count.ToString();
            GoalCountText = goals.Count.ToString();
            BudgetCountText = budgets.Count.ToString();
            DataSummaryText = $"{transactions.Count} transactions, {accounts.Count} accounts, {budgets.Count} budgets this month and {goals.Count} goals stored locally.";

            RefreshStorageInfo();
            OnPropertyChanged(nameof(UserDisplayName));
            OnPropertyChanged(nameof(Username));
            OnPropertyChanged(nameof(UserInitial));
            OnPropertyChanged(nameof(UserSinceText));
            OnPropertyChanged(nameof(AppVersion));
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
    private void UseLightTheme() => _theme.Apply(AppTheme.Light);

    [RelayCommand]
    private void UseDarkTheme() => _theme.Apply(AppTheme.Dark);

    [RelayCommand]
    private void ToggleTheme() => _theme.Toggle();

    [RelayCommand]
    private void OpenDataFolder()
    {
        try
        {
            _dialogs.OpenFolder(DataFolder);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private async Task CreateBackupAsync()
    {
        IsWorking = true;
        ErrorMessage = string.Empty;

        try
        {
            var path = await _maintenance.CreateBackupAsync();
            BackupPathText = path;
            LastBackupText = $"Backup created at {DateTime.Now:HH:mm}";
            RefreshStorageInfo();
            _toast.Show("Backup created", $"Saved to {Path.GetFileName(path)}.");
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            _dialogs.ShowError("Backup failed", ex.Message);
        }
        finally
        {
            IsWorking = false;
        }
    }

    [RelayCommand]
    private async Task ExportTransactionsAsync()
    {
        IsWorking = true;
        ErrorMessage = string.Empty;

        try
        {
            var transactions = await _repository.GetTransactionsAsync();
            if (transactions.Count == 0)
            {
                _toast.Show("Nothing to export", "Add transactions first.", ToastKind.Info);
                return;
            }

            var path = await _export.ExportTransactionsAsync(transactions);
            if (!string.IsNullOrWhiteSpace(path))
            {
                _toast.Show("Transactions exported", $"{Path.GetFileName(path)} was saved.");
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            _dialogs.ShowError("Export failed", ex.Message);
        }
        finally
        {
            IsWorking = false;
        }
    }

    [RelayCommand]
    private async Task ReloadDemoDataAsync()
    {
        if (!_dialogs.Confirm(
                "Reload demo data",
                $"This replaces all finance data for \"{UserDisplayName}\" with the six-month demo dataset.\n\n" +
                "A backup is created first. Your login stays the same. Continue?"))
        {
            return;
        }

        await ResetAsync(true, "Demo data reloaded");
    }

    [RelayCommand]
    private async Task ClearAllDataAsync()
    {
        if (!_dialogs.Confirm(
                "Clear all finance data",
                $"This deletes every account, transaction, budget, goal and contribution for \"{UserDisplayName}\".\n\n" +
                "A backup is created first. Your login stays the same. Continue?"))
        {
            return;
        }

        await ResetAsync(false, "Finance data cleared");
    }

    [RelayCommand]
    private void ShowDatabasePath()
        => _dialogs.ShowInfo("Database location", DatabasePath);

    private async Task ResetAsync(bool includeDemoData, string title)
    {
        IsWorking = true;
        ErrorMessage = string.Empty;

        try
        {
            var backupPath = await _maintenance.ResetUserDataAsync(includeDemoData);
            BackupPathText = backupPath;
            LastBackupText = $"Safety backup: {Path.GetFileName(backupPath)}";
            await LoadAsync();
            _toast.Show(title, includeDemoData ? "A fresh demo dataset is ready." : "Your account is empty and ready.");
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            _dialogs.ShowError("Reset failed", ex.Message);
        }
        finally
        {
            IsWorking = false;
        }
    }

    private void RefreshStorageInfo()
    {
        try
        {
            var file = new FileInfo(_appInfo.DatabasePath);
            DatabaseSizeText = file.Exists
                ? $"{file.Length / 1024d:0.#} KB · SQLite"
                : "Not created yet";
        }
        catch
        {
            DatabaseSizeText = "SQLite";
        }
    }

    private void OnThemeChanged(object? sender, EventArgs e) => UpdateThemeProperties();

    private void UpdateThemeProperties()
    {
        IsDarkTheme = _theme.Current == AppTheme.Dark;
        ThemeDescription = IsDarkTheme
            ? "Premium dark · reduced glare for evening use"
            : "Premium light · warm paper-like surfaces";
    }
}
