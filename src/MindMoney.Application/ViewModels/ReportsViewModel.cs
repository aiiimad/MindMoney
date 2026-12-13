using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindMoney.Application.Common;
using MindMoney.Application.Reporting;
using MindMoney.Application.Services;
using MindMoney.Core.Analytics;
using MindMoney.Core.Contracts;

namespace MindMoney.Application.ViewModels;

public sealed partial class ReportsViewModel : PageViewModel
{
    private readonly IFinanceRepository _repository;
    private readonly IExportService _export;
    private readonly IToastService _toast;
    private DateOnly _anchor;
    private FinancialReport? _currentReport;

    public ReportsViewModel(IFinanceRepository repository, IExportService export, IToastService toast)
    {
        _repository = repository;
        _export = export;
        _toast = toast;
        _anchor = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);
    }

    public ObservableCollection<HealthComponentItem> HealthComponents { get; } = new();
    public ObservableCollection<InsightItem> Insights { get; } = new();
    public ObservableCollection<GoalItem> Goals { get; } = new();
    public ObservableCollection<ReportContributionItem> Contributions { get; } = new();

    [ObservableProperty]
    private ReportPeriod _period = ReportPeriod.Monthly;

    [ObservableProperty]
    private string _periodTitle = string.Empty;

    [ObservableProperty]
    private string _rangeLabel = string.Empty;

    [ObservableProperty]
    private string _comparisonLabel = string.Empty;

    [ObservableProperty]
    private string _incomeText = "—";

    [ObservableProperty]
    private string _expenseText = "—";

    [ObservableProperty]
    private string _netText = "—";

    [ObservableProperty]
    private string _savingsRateText = "—";

    [ObservableProperty]
    private string _previousIncomeText = "—";

    [ObservableProperty]
    private string _previousExpenseText = "—";

    [ObservableProperty]
    private string _incomeChangeText = string.Empty;

    [ObservableProperty]
    private string _expenseChangeText = string.Empty;

    [ObservableProperty]
    private string _transactionCountText = string.Empty;

    [ObservableProperty]
    private string _monthCountText = string.Empty;

    [ObservableProperty]
    private string _topCategoryText = "No spending recorded";

    [ObservableProperty]
    private string _forecastIncomeText = "—";

    [ObservableProperty]
    private string _forecastExpenseText = "—";

    [ObservableProperty]
    private string _forecastProjectedText = "—";

    [ObservableProperty]
    private string _forecastNote = string.Empty;

    [ObservableProperty]
    private string _forecastConfidenceText = string.Empty;

    [ObservableProperty]
    private string _forecastShortfallText = string.Empty;

    [ObservableProperty]
    private bool _hasShortfall;

    [ObservableProperty]
    private int _healthScore;

    [ObservableProperty]
    private double _healthPercent;

    [ObservableProperty]
    private string _healthLabel = string.Empty;

    [ObservableProperty]
    private string _healthSummary = string.Empty;

    [ObservableProperty]
    private bool _hasData;

    [ObservableProperty]
    private bool _hasCategories;

    [ObservableProperty]
    private bool _hasInsights;

    [ObservableProperty]
    private bool _hasGoals;

    [ObservableProperty]
    private bool _hasContributions;

    [ObservableProperty]
    private bool _hasForecast;

    [ObservableProperty]
    private IReadOnlyList<MonthlyPoint> _trend = Array.Empty<MonthlyPoint>();

    [ObservableProperty]
    private IReadOnlyList<CategorySlice> _categorySlices = Array.Empty<CategorySlice>();

    [ObservableProperty]
    private IReadOnlyList<ReportCategoryLine> _categoryLines = Array.Empty<ReportCategoryLine>();

    public bool IsMonthly => Period == ReportPeriod.Monthly;
    public bool IsAnnual => Period == ReportPeriod.Annual;
    public string PeriodDescription => IsMonthly ? "One month, six-month context" : "Calendar year, monthly detail";
    public bool CanGoNext => IsMonthly
        ? _anchor < new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1)
        : _anchor.Year < DateTime.Today.Year;

    public override async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            var from = IsMonthly
                ? new DateOnly(_anchor.Year, _anchor.Month, 1)
                : new DateOnly(_anchor.Year, 1, 1);
            var to = IsMonthly ? from.AddMonths(1) : new DateOnly(_anchor.Year + 1, 1, 1);

            var accountsTask = _repository.GetAccountsAsync();
            var transactionsTask = _repository.GetTransactionsAsync();
            var goalsTask = _repository.GetGoalsAsync();
            var budgetsTask = _repository.GetBudgetsAsync(
                IsMonthly ? from : new DateOnly(_anchor.Year, 1, 1),
                IsMonthly ? from : new DateOnly(_anchor.Year, 12, 1));

            await Task.WhenAll(accountsTask, transactionsTask, goalsTask, budgetsTask);

            var report = FinancialReportBuilder.Build(
                Period,
                _anchor,
                await accountsTask,
                await transactionsTask,
                await budgetsTask,
                await goalsTask,
                today);

            _currentReport = report;
            PeriodTitle = report.Title;
            RangeLabel = report.RangeLabel;
            ComparisonLabel = report.ComparisonLabel;
            IncomeText = report.IncomeText;
            ExpenseText = report.ExpenseText;
            NetText = report.NetText;
            SavingsRateText = report.SavingsRateText;
            PreviousIncomeText = report.PreviousIncomeText;
            PreviousExpenseText = report.PreviousExpenseText;
            IncomeChangeText = BuildChange(report.Income, report.PreviousIncome);
            ExpenseChangeText = BuildChange(report.Expense, report.PreviousExpense);
            TransactionCountText = report.TransactionCountText;
            MonthCountText = $"{report.MonthsWithData} active month{(report.MonthsWithData == 1 ? string.Empty : "s")}";
            Trend = report.Trend;
            CategoryLines = report.Categories;
            CategorySlices = report.Categories
                .Where(c => c.Amount > 0)
                .Select(c => new CategorySlice(c.CategoryId, c.Name, c.Icon, c.Color, c.Amount, c.Share))
                .ToList();
            HasCategories = report.Categories.Any(c => c.Amount > 0);
            TopCategoryText = report.Categories.FirstOrDefault(c => c.Amount > 0) is { } top
                ? $"{top.Icon} {top.Name} · {top.AmountText} · {top.ShareText}"
                : "No spending recorded";

            HealthScore = report.Health.Score;
            HealthPercent = Math.Clamp(report.Health.Score, 0, 100);
            HealthLabel = report.Health.Label;
            HealthSummary = report.Health.Summary;
            HealthComponents.Clear();
            foreach (var component in report.Health.Components)
            {
                HealthComponents.Add(ItemFactory.Health(component));
            }

            Insights.Clear();
            foreach (var insight in report.Insights)
            {
                Insights.Add(ItemFactory.Insight(insight));
            }

            HasInsights = Insights.Count > 0;

            ForecastIncomeText = MoneyFormat.Dh(report.Forecast.ExpectedIncome, false);
            ForecastExpenseText = MoneyFormat.Dh(report.Forecast.ExpectedExpense, false);
            ForecastProjectedText = MoneyFormat.Dh(report.Forecast.ProjectedBalance, false);
            ForecastNote = report.Forecast.Note;
            ForecastConfidenceText = report.Forecast.Confidence switch
            {
                ForecastConfidence.High => "High confidence",
                ForecastConfidence.Medium => "Medium confidence",
                _ => "Low confidence"
            };
            HasShortfall = report.Forecast.PotentialShortfall > 0;
            ForecastShortfallText = HasShortfall
                ? $"Estimated shortfall {MoneyFormat.Dh(report.Forecast.PotentialShortfall, false)}"
                : "No shortfall estimated";
            HasForecast = report.Forecast.HasHistory || report.TransactionCount > 0;

            Goals.Clear();
            foreach (var goal in report.Goals)
            {
                Goals.Add(ItemFactory.Goal(goal));
            }

            HasGoals = Goals.Count > 0;

            Contributions.Clear();
            var names = report.Goals.ToDictionary(g => g.Id, g => g.Name);
            foreach (var contribution in report.Contributions)
            {
                Contributions.Add(ItemFactory.ReportContribution(contribution, names));
            }

            HasContributions = Contributions.Count > 0;
            HasData = report.TransactionCount > 0;
            OnPropertyChanged(nameof(CanGoNext));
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
    private async Task ShowMonthlyAsync()
    {
        Period = ReportPeriod.Monthly;
        _anchor = new DateOnly(_anchor.Year, Math.Min(_anchor.Month, 12), 1);
        var today = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);
        if (_anchor > today)
        {
            _anchor = today;
        }

        OnPeriodChanged();
        await LoadAsync();
    }

    [RelayCommand]
    private async Task ShowAnnualAsync()
    {
        Period = ReportPeriod.Annual;
        _anchor = new DateOnly(_anchor.Year, 1, 1);
        OnPeriodChanged();
        await LoadAsync();
    }

    [RelayCommand]
    private async Task PreviousAsync()
    {
        _anchor = IsMonthly ? _anchor.AddMonths(-1) : new DateOnly(_anchor.Year - 1, 1, 1);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task NextAsync()
    {
        if (!CanGoNext)
        {
            return;
        }

        _anchor = IsMonthly ? _anchor.AddMonths(1) : new DateOnly(_anchor.Year + 1, 1, 1);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task ExportCsvAsync() => await ExportAsync(ReportFormat.Csv);

    [RelayCommand]
    private async Task ExportHtmlAsync() => await ExportAsync(ReportFormat.Html);

    private async Task ExportAsync(ReportFormat format)
    {
        if (_currentReport is null)
        {
            return;
        }

        try
        {
            var path = await _export.ExportReportAsync(_currentReport, format);
            if (string.IsNullOrWhiteSpace(path))
            {
                return;
            }

            _toast.Show("Report exported", $"{Path.GetFileName(path)} was saved.");
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            _toast.Show("Export failed", ex.Message, ToastKind.Error);
        }
    }

    private void OnPeriodChanged()
    {
        OnPropertyChanged(nameof(IsMonthly));
        OnPropertyChanged(nameof(IsAnnual));
        OnPropertyChanged(nameof(PeriodDescription));
        OnPropertyChanged(nameof(CanGoNext));
        ErrorMessage = string.Empty;
    }

    private string BuildChange(decimal current, decimal previous)
    {
        if (previous <= 0)
        {
            return current > 0 ? "New this period" : "No previous data";
        }

        var change = (current - previous) / previous;
        var arrow = change >= 0 ? "↑" : "↓";
        return $"{arrow} {MoneyFormat.Percent(Math.Abs((double)change), true)} {ComparisonLabel}";
    }
}
