using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MindMoney.Application.Common;
using MindMoney.Core.Analytics;
using MindMoney.Core.Contracts;

namespace MindMoney.Application.ViewModels;

public sealed partial class DashboardViewModel(
    IFinanceRepository repository,
    IUserSession session) : PageViewModel
{
    public ObservableCollection<TransactionItem> RecentTransactions { get; } = new();
    public ObservableCollection<BudgetItem> Budgets { get; } = new();
    public ObservableCollection<InsightItem> Insights { get; } = new();
    public ObservableCollection<GoalItem> Goals { get; } = new();
    public ObservableCollection<HealthComponentItem> HealthComponents { get; } = new();
    public ObservableCollection<AccountItem> Accounts { get; } = new();
    public ObservableCollection<ObligationItem> Obligations { get; } = new();

    [ObservableProperty]
    private IReadOnlyList<MonthlyPoint> _trend = Array.Empty<MonthlyPoint>();

    [ObservableProperty]
    private IReadOnlyList<CategorySlice> _categorySlices = Array.Empty<CategorySlice>();

    [ObservableProperty]
    private string _monthName = string.Empty;

    [ObservableProperty]
    private string _greetingText = string.Empty;

    [ObservableProperty]
    private string _balanceText = "—";

    [ObservableProperty]
    private string _balanceCaption = "Across your accounts";

    [ObservableProperty]
    private string _incomeText = "—";

    [ObservableProperty]
    private string _incomeChangeText = string.Empty;

    [ObservableProperty]
    private string _expenseText = "—";

    [ObservableProperty]
    private string _expenseChangeText = string.Empty;

    [ObservableProperty]
    private string _netText = "—";

    [ObservableProperty]
    private string _netCaption = string.Empty;

    [ObservableProperty]
    private string _savingsRateText = "—";

    [ObservableProperty]
    private string _savingsCaption = "of income kept";

    [ObservableProperty]
    private string _accountCountText = string.Empty;

    [ObservableProperty]
    private int _healthScore;

    [ObservableProperty]
    private double _healthPercent;

    [ObservableProperty]
    private string _healthLabel = string.Empty;

    [ObservableProperty]
    private string _healthSummary = string.Empty;

    [ObservableProperty]
    private string _budgetOverviewText = string.Empty;

    [ObservableProperty]
    private string _spendingCaption = string.Empty;

    [ObservableProperty]
    private string _topCategoryText = "No spending yet";

    [ObservableProperty]
    private string _goalsSummaryText = string.Empty;

    [ObservableProperty]
    private string _forecastIncomeText = "—";

    [ObservableProperty]
    private string _forecastExpenseText = "—";

    [ObservableProperty]
    private string _forecastNetText = "—";

    [ObservableProperty]
    private string _forecastProjectedText = "—";

    [ObservableProperty]
    private string _forecastConfidenceText = string.Empty;

    [ObservableProperty]
    private string _forecastNote = string.Empty;

    [ObservableProperty]
    private string _forecastShortfallText = string.Empty;

    [ObservableProperty]
    private bool _hasData;

    [ObservableProperty]
    private bool _hasInsights;

    [ObservableProperty]
    private bool _hasGoals;

    [ObservableProperty]
    private bool _hasBudgets;

    [ObservableProperty]
    private bool _hasObligations;

    [ObservableProperty]
    private bool _hasBudgetWarnings;

    [ObservableProperty]
    private bool _hasForecastShortfall;

    [ObservableProperty]
    private string _obligationsCaption = string.Empty;

    public override async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            var month = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);
            MonthName = MoneyFormat.Month(month);
            var firstName = (session.CurrentUser?.DisplayName ?? "there").Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "there";
            GreetingText = $"{(DateTime.Now.Hour < 12 ? "Good morning" : DateTime.Now.Hour < 18 ? "Good afternoon" : "Good evening")}, {firstName}.";

            var accountsTask = repository.GetAccountsAsync();
            var transactionsTask = repository.GetTransactionsAsync();
            var budgetsTask = repository.GetBudgetsAsync(month);
            var goalsTask = repository.GetGoalsAsync();
            await Task.WhenAll(accountsTask, transactionsTask, budgetsTask, goalsTask);

            var accounts = await accountsTask;
            var transactions = await transactionsTask;
            var budgets = await budgetsTask;
            var goals = await goalsTask;

            var summary = FinancialAnalytics.Summarize(transactions, month);
            var previous = FinancialAnalytics.Summarize(transactions, month.AddMonths(-1));
            var balance = FinancialAnalytics.TotalBalance(accounts, transactions);
            var health = FinancialAnalytics.CalculateHealth(transactions, budgets, goals, accounts, month);

            BalanceText = MoneyFormat.Dh(balance);
            BalanceCaption = $"{accounts.Count} account{(accounts.Count == 1 ? string.Empty : "s")} · local and private";
            AccountCountText = accounts.Count == 1 ? "1 account" : $"{accounts.Count} accounts";
            IncomeText = MoneyFormat.Dh(summary.Income, false);
            ExpenseText = MoneyFormat.Dh(summary.Expense, false);
            NetText = MoneyFormat.SignedDh(summary.Net);
            NetCaption = summary.Net >= 0 ? "left after expenses" : "more spent than earned";
            SavingsRateText = summary.Income > 0 ? MoneyFormat.Percent(summary.SavingsRate) : "—";
            SavingsCaption = summary.Income > 0 ? "of income kept this month" : "add income to calculate";
            IncomeChangeText = BuildDelta(summary.Income, previous.Income, "income");
            ExpenseChangeText = BuildDelta(summary.Expense, previous.Expense, "spending");

            HealthScore = health.Score;
            HealthPercent = Math.Clamp(health.Score, 0, 100);
            HealthLabel = health.Label;
            HealthSummary = health.Summary;

            HealthComponents.Clear();
            foreach (var component in health.Components)
            {
                HealthComponents.Add(ItemFactory.Health(component));
            }

            var usages = FinancialAnalytics.BuildBudgetUsages(budgets, transactions, month);
            Budgets.Clear();
            foreach (var usage in usages.OrderByDescending(u => u.Ratio).Take(3))
            {
                Budgets.Add(ItemFactory.Budget(usage));
            }

            var over = usages.Count(u => u.IsOver);
            HasBudgetWarnings = over > 0;
            BudgetOverviewText = usages.Count == 0
                ? "No budgets yet for this month"
                : over == 0
                    ? $"{usages.Count} budget{(usages.Count == 1 ? string.Empty : "s")} on track"
                    : $"{over} over budget · {usages.Count} tracked";
            HasBudgets = usages.Count > 0;

            var categories = FinancialAnalytics.CategoryBreakdown(transactions, month);
            CategorySlices = categories.Take(6).ToList();
            SpendingCaption = $"{MoneyFormat.Dh(summary.Expense, false)} spent in {MoneyFormat.MonthShort(month)}";
            TopCategoryText = categories.Count == 0
                ? "No spending yet"
                : $"{categories[0].Icon} {categories[0].Name} · {MoneyFormat.Percent(categories[0].Share)} of spend";

            Goals.Clear();
            foreach (var goal in goals.OrderBy(g => g.IsCompleted).ThenBy(g => g.Deadline ?? DateOnly.MaxValue).Take(3))
            {
                Goals.Add(ItemFactory.Goal(goal));
            }

            HasGoals = goals.Count > 0;
            var completed = goals.Count(g => g.IsCompleted);
            GoalsSummaryText = goals.Count == 0
                ? "Create a goal and start funding it"
                : $"{completed} of {goals.Count} completed · {MoneyFormat.Dh(goals.Sum(g => g.SavedAmount), false)} saved";

            var trend = FinancialAnalytics.MonthlyTrend(transactions, month, 6);
            Trend = trend;

            var forecast = FinancialAnalytics.Forecast(transactions, accounts, month);
            ForecastIncomeText = MoneyFormat.Dh(forecast.ExpectedIncome, false);
            ForecastExpenseText = MoneyFormat.Dh(forecast.ExpectedExpense, false);
            ForecastNetText = MoneyFormat.SignedDh(forecast.ExpectedNet);
            ForecastProjectedText = MoneyFormat.Dh(forecast.ProjectedBalance, false);
            ForecastConfidenceText = forecast.Confidence switch
            {
                ForecastConfidence.High => "High confidence · 3 months",
                ForecastConfidence.Medium => "Medium confidence · 2 months",
                _ => "Low confidence · limited history"
            };
            ForecastNote = forecast.Note;
            HasForecastShortfall = forecast.PotentialShortfall > 0;
            ForecastShortfallText = HasForecastShortfall
                ? $"Projected shortfall of {MoneyFormat.Dh(forecast.PotentialShortfall, false)}. Review upcoming expenses."
                : "No shortfall projected from current history.";

            var insights = FinancialAnalytics.BuildInsights(transactions, budgets, goals, accounts, month);
            Insights.Clear();
            foreach (var insight in insights.Take(4))
            {
                Insights.Add(ItemFactory.Insight(insight));
            }

            HasInsights = Insights.Count > 0;

            var obligations = FinancialAnalytics.DetectRecurringObligations(transactions, DateOnly.FromDateTime(DateTime.Today));
            Obligations.Clear();
            foreach (var obligation in obligations)
            {
                Obligations.Add(new ObligationItem(
                    obligation.Name,
                    obligation.CategoryName,
                    obligation.Icon,
                    MoneyFormat.Dh(obligation.Amount, false),
                    $"Expected {MoneyFormat.ShortDate(obligation.NextDue)}",
                    obligation.Occurrences));
            }

            HasObligations = Obligations.Count > 0;
            ObligationsCaption = HasObligations
                ? "Detected from repeated notes, similar amounts and monthly intervals."
                : "Add consistent notes to recurring payments so they can be detected.";

            Accounts.Clear();
            var balances = FinancialAnalytics.AccountBalances(accounts, transactions);
            foreach (var account in accounts.OrderByDescending(a => balances.GetValueOrDefault(a.Id)))
            {
                var count = transactions.Count(t => t.AccountId == account.Id);
                Accounts.Add(ItemFactory.Account(account, balances.GetValueOrDefault(account.Id), count, accounts.Count));
            }

            RecentTransactions.Clear();
            foreach (var transaction in transactions.Take(6))
            {
                RecentTransactions.Add(ItemFactory.Transaction(transaction));
            }

            HasData = transactions.Count > 0;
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

    private static string BuildDelta(decimal current, decimal previous, string label)
    {
        if (previous <= 0)
        {
            return $"No {label} last month";
        }

        var change = (current - previous) / previous;
        var arrow = change >= 0 ? "↑" : "↓";
        return $"{arrow} {MoneyFormat.Percent(Math.Abs((double)change), true)} vs last month";
    }
}
