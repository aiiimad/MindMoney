using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindMoney.Application.Common;
using MindMoney.Core.Analytics;
using MindMoney.Core.Contracts;
using MindMoney.Core.Models;

namespace MindMoney.Application.ViewModels;

public sealed partial class SimulatorViewModel(IFinanceRepository repository) : PageViewModel
{
    private readonly List<Account> _accounts = new();
    private readonly List<Transaction> _transactions = new();
    private readonly List<SavingsGoal> _goals = new();
    private decimal _currentBalance;
    private bool _loaded;

    public ObservableCollection<SimulatorCategoryOption> CategoryOptions { get; } = new();
    public ObservableCollection<HorizonOption> HorizonOptions { get; } = new()
    {
        new(3, "3 months"),
        new(6, "6 months"),
        new(12, "12 months"),
        new(24, "24 months")
    };

    [ObservableProperty]
    private SimulatorCategoryOption? _selectedCategory;

    [ObservableProperty]
    private HorizonOption? _selectedHorizon;

    [ObservableProperty]
    private string _categoryReductionText = "10";

    [ObservableProperty]
    private string _additionalSavingsText = "0";

    [ObservableProperty]
    private string _oneTimePurchaseText = "0";

    [ObservableProperty]
    private string _recurringIncreaseText = "0";

    [ObservableProperty]
    private bool _hasData;

    [ObservableProperty]
    private bool _hasResult;

    [ObservableProperty]
    private bool _hasShortfall;

    [ObservableProperty]
    private bool _hasNextGoal;

    [ObservableProperty]
    private string _baselineIncomeText = "—";

    [ObservableProperty]
    private string _baselineExpenseText = "—";

    [ObservableProperty]
    private string _scenarioExpenseText = "—";

    [ObservableProperty]
    private string _baselineSavingsText = "—";

    [ObservableProperty]
    private string _scenarioSavingsText = "—";

    [ObservableProperty]
    private string _projectedCashText = "—";

    [ObservableProperty]
    private string _additionalSavedText = "—";

    [ObservableProperty]
    private string _savingsRateText = "—";

    [ObservableProperty]
    private string _monthsToGoalText = "—";

    [ObservableProperty]
    private string _bufferText = "—";

    [ObservableProperty]
    private string _shortfallText = string.Empty;

    [ObservableProperty]
    private string _narrative = string.Empty;

    [ObservableProperty]
    private string _assumptionsText = string.Empty;

    [ObservableProperty]
    private string _historyNote = string.Empty;

    [ObservableProperty]
    private string _goalNameText = "No active goal";

    [ObservableProperty]
    private IReadOnlyList<ProjectionPoint> _projectionPoints = Array.Empty<ProjectionPoint>();

    public override async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            var selectedCategoryId = SelectedCategory?.CategoryId;
            var accounts = await repository.GetAccountsAsync();
            var transactions = await repository.GetTransactionsAsync();
            var goals = await repository.GetGoalsAsync();
            var categories = await repository.GetCategoriesAsync();

            _accounts.Clear();
            _accounts.AddRange(accounts);
            _transactions.Clear();
            _transactions.AddRange(transactions);
            _goals.Clear();
            _goals.AddRange(goals);
            _currentBalance = FinancialAnalytics.TotalBalance(_accounts, _transactions);

            CategoryOptions.Clear();
            CategoryOptions.Add(new SimulatorCategoryOption("All spending", null));
            foreach (var category in categories.Where(c => c.Type == TransactionType.Expense))
            {
                CategoryOptions.Add(new SimulatorCategoryOption($"{category.Icon} {category.Name}", category.Id));
            }

            SelectedCategory = CategoryOptions.FirstOrDefault(c => c.CategoryId == selectedCategoryId) ?? CategoryOptions[0];
            SelectedHorizon ??= HorizonOptions[1];

            _loaded = true;
            HasData = _transactions.Count > 0;
            RunSimulation();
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
    private void Run() => RunSimulation();

    private void RunSimulation()
    {
        ErrorMessage = string.Empty;

        if (!InputParsing.TryPercent(CategoryReductionText, out var reductionPercent))
        {
            ErrorMessage = "Category reduction must be between 0 and 100%.";
            return;
        }

        if (!InputParsing.TryOptionalAmount(AdditionalSavingsText, out var additionalSavings))
        {
            ErrorMessage = "Additional monthly savings must be zero or more.";
            return;
        }

        if (!InputParsing.TryOptionalAmount(OneTimePurchaseText, out var oneTimePurchase))
        {
            ErrorMessage = "One-time purchase must be zero or more.";
            return;
        }

        if (!InputParsing.TryOptionalAmount(RecurringIncreaseText, out var recurringIncrease))
        {
            ErrorMessage = "Recurring expense increase must be zero or more.";
            return;
        }

        if (reductionPercent > 0 && SelectedCategory?.CategoryId is null)
        {
            ErrorMessage = "Choose a category before applying a reduction.";
            return;
        }

        var horizon = SelectedHorizon?.Months ?? 6;
        var today = DateOnly.FromDateTime(DateTime.Today);
        var month = new DateOnly(today.Year, today.Month, 1);

        var result = FinancialAnalytics.Simulate(
            _accounts,
            _transactions,
            _goals,
            month,
            new SimulationInput(
                SelectedCategory?.CategoryId,
                reductionPercent,
                additionalSavings,
                oneTimePurchase,
                recurringIncrease,
                horizon));

        HasResult = true;
        BaselineIncomeText = MoneyFormat.Dh(result.BaselineMonthlyIncome, false);
        BaselineExpenseText = MoneyFormat.Dh(result.BaselineMonthlyExpense, false);
        ScenarioExpenseText = MoneyFormat.Dh(result.ScenarioMonthlyExpense, false);
        BaselineSavingsText = MoneyFormat.SignedDh(result.BaselineMonthlySavings);
        ScenarioSavingsText = MoneyFormat.SignedDh(result.ScenarioMonthlySavings);
        ProjectedCashText = MoneyFormat.Dh(result.ProjectedCash);
        AdditionalSavedText = MoneyFormat.Dh(result.AdditionalSavedOverHorizon, false);
        SavingsRateText = result.BaselineMonthlyIncome > 0 ? MoneyFormat.Percent((double)result.SavingsRate) : "—";
        BufferText = $"{result.EmergencyBufferMonths:0.0} months";
        HasNextGoal = result.NextGoalName is not null;
        GoalNameText = result.NextGoalName ?? "No active goal";
        MonthsToGoalText = result.NextGoalName is null
            ? "No active goal"
            : result.MonthsToGoal == 0
                ? "Already funded"
                : $"{result.MonthsToGoal} month{(result.MonthsToGoal == 1 ? string.Empty : "s")}";

        HasShortfall = result.PotentialShortfall > 0;
        ShortfallText = HasShortfall
            ? $"Projected cash falls short by {MoneyFormat.Dh(result.PotentialShortfall, false)} over this horizon."
            : "Projected cash stays positive over this horizon.";

        var categoryName = SelectedCategory?.CategoryId is null ? null : SelectedCategory.Label;
        var changeText = result.ScenarioMonthlySavings - result.BaselineMonthlySavings;
        var direction = changeText >= 0 ? "improves" : "reduces";
        Narrative = categoryName is null
            ? $"Over {horizon} months, this scenario {direction} your monthly net by {MoneyFormat.Dh(Math.Abs(changeText), false)} " +
              $"and projects {MoneyFormat.Dh(result.ProjectedCash, false)} in cash."
            : $"Cutting {categoryName} by {reductionPercent:0.#}% {direction} your monthly net by " +
              $"{MoneyFormat.Dh(Math.Abs(changeText), false)}. Over {horizon} months, projected cash is " +
              $"{MoneyFormat.Dh(result.ProjectedCash, false)}.";

        HistoryNote = result.MonthsOfHistory == 0
            ? "No completed months of history yet. The simulation uses the current month only or zero values."
            : $"Based on {result.MonthsOfHistory} month{(result.MonthsOfHistory == 1 ? string.Empty : "s")} of actual income and expenses. " +
              "Additional savings are treated as a reallocation, not extra income.";

        AssumptionsText = "Assumes the next months look like the recent average. " +
                          "One-time purchases are subtracted once; recurring increases and additional savings repeat every month. " +
                          "This is a planning tool, not a guarantee.";

        var points = new List<ProjectionPoint>
        {
            new("Now", _currentBalance, _currentBalance - Math.Max(0, oneTimePurchase))
        };

        for (var i = 1; i <= horizon; i++)
        {
            var label = month.AddMonths(i).ToString("MMM");
            var baseline = _currentBalance + (result.BaselineMonthlySavings * i);
            var scenario = _currentBalance + (result.ScenarioMonthlySavings * i) - Math.Max(0, oneTimePurchase);
            points.Add(new ProjectionPoint(label, Math.Round(baseline, 2), Math.Round(scenario, 2)));
        }

        ProjectionPoints = points;
    }

    partial void OnSelectedCategoryChanged(SimulatorCategoryOption? value)
    {
        if (_loaded)
        {
            RunSimulation();
        }
    }

    partial void OnSelectedHorizonChanged(HorizonOption? value)
    {
        if (_loaded)
        {
            RunSimulation();
        }
    }
}
