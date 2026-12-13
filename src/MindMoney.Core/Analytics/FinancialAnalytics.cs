using System.Globalization;
using MindMoney.Core.Models;

namespace MindMoney.Core.Analytics;

/// <summary>
/// Pure, deterministic finance calculations used by the dashboard, reports, assistant,
/// simulator and insights. No database or UI dependency.
/// </summary>
public static class FinancialAnalytics
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("fr-MA");
    private static readonly decimal[] ForecastWeights = { 0.5m, 0.3m, 0.2m };

    public static DateOnly MonthStart(DateOnly date) => new(date.Year, date.Month, 1);

    public static MonthSummary Summarize(IEnumerable<Transaction> transactions, DateOnly month)
    {
        var target = MonthStart(month);
        return SummarizeRange(transactions, target, target.AddMonths(1));
    }

    public static MonthSummary SummarizeRange(
        IEnumerable<Transaction> transactions,
        DateOnly fromInclusive,
        DateOnly toExclusive)
    {
        decimal income = 0;
        decimal expense = 0;

        foreach (var transaction in transactions)
        {
            if (transaction.Date < fromInclusive || transaction.Date >= toExclusive)
            {
                continue;
            }

            if (transaction.Type == TransactionType.Income)
            {
                income += transaction.Amount;
            }
            else
            {
                expense += transaction.Amount;
            }
        }

        return new MonthSummary(MonthStart(fromInclusive), income, expense);
    }

    public static IReadOnlyList<MonthlyPoint> MonthlyTrend(
        IEnumerable<Transaction> transactions,
        DateOnly endMonth,
        int count = 6)
    {
        if (count <= 0)
        {
            return Array.Empty<MonthlyPoint>();
        }

        var list = transactions as IReadOnlyCollection<Transaction> ?? transactions.ToList();
        var last = MonthStart(endMonth);
        var result = new List<MonthlyPoint>(count);

        for (var i = count - 1; i >= 0; i--)
        {
            var month = last.AddMonths(-i);
            var summary = Summarize(list, month);
            result.Add(new MonthlyPoint(month, summary.Income, summary.Expense));
        }

        return result;
    }

    public static IReadOnlyList<CategorySlice> CategoryBreakdown(
        IEnumerable<Transaction> transactions,
        DateOnly month,
        TransactionType type = TransactionType.Expense)
    {
        var target = MonthStart(month);
        return CategoryBreakdownRange(transactions, target, target.AddMonths(1), type);
    }

    public static IReadOnlyList<CategorySlice> CategoryBreakdownRange(
        IEnumerable<Transaction> transactions,
        DateOnly fromInclusive,
        DateOnly toExclusive,
        TransactionType type = TransactionType.Expense)
    {
        var groups = transactions
            .Where(t => t.Type == type && t.Date >= fromInclusive && t.Date < toExclusive && t.Category is not null)
            .GroupBy(t => t.CategoryId)
            .Select(group => new
            {
                Category = group.First().Category!,
                Amount = group.Sum(t => t.Amount)
            })
            .OrderByDescending(x => x.Amount)
            .ToList();

        var total = groups.Sum(x => x.Amount);

        return groups
            .Select(x => new CategorySlice(
                x.Category.Id,
                x.Category.Name,
                x.Category.Icon,
                x.Category.Color,
                x.Amount,
                total <= 0 ? 0 : (double)(x.Amount / total)))
            .ToList();
    }

    public static IReadOnlyList<BudgetUsage> BuildBudgetUsages(
        IEnumerable<Budget> budgets,
        IEnumerable<Transaction> transactions,
        DateOnly month)
    {
        var target = MonthStart(month);
        var previous = target.AddMonths(-1);
        var list = transactions as IReadOnlyCollection<Transaction> ?? transactions.ToList();

        var spentByCategory = list
            .Where(t => t.Type == TransactionType.Expense && MonthStart(t.Date) == target)
            .GroupBy(t => t.CategoryId)
            .ToDictionary(group => group.Key, group => group.Sum(t => t.Amount));

        var previousByCategory = list
            .Where(t => t.Type == TransactionType.Expense && MonthStart(t.Date) == previous)
            .GroupBy(t => t.CategoryId)
            .ToDictionary(group => group.Key, group => group.Sum(t => t.Amount));

        return budgets
            .Where(b => MonthStart(b.Month) == target && b.Category is not null && b.Limit > 0)
            .Select(b => new BudgetUsage(
                b.Id,
                b.CategoryId,
                b.Category!.Name,
                b.Category.Icon,
                b.Category.Color,
                b.Limit,
                spentByCategory.GetValueOrDefault(b.CategoryId),
                previousByCategory.GetValueOrDefault(b.CategoryId)))
            .OrderByDescending(b => b.Ratio)
            .ToList();
    }

    public static decimal AccountBalance(Account account, IEnumerable<Transaction> transactions)
        => account.StartingBalance
           + transactions.Where(t => t.AccountId == account.Id).Sum(t => t.SignedAmount);

    public static IReadOnlyDictionary<int, decimal> AccountBalances(
        IEnumerable<Account> accounts,
        IEnumerable<Transaction> transactions)
    {
        var list = transactions as IReadOnlyCollection<Transaction> ?? transactions.ToList();
        return accounts.ToDictionary(a => a.Id, a => AccountBalance(a, list));
    }

    public static decimal TotalBalance(IEnumerable<Account> accounts, IEnumerable<Transaction> transactions)
        => accounts.Sum(a => a.StartingBalance) + transactions.Sum(t => t.SignedAmount);

    /// <summary>Weighted average of the last three months of expenses (50/30/20).</summary>
    public static decimal ForecastExpense(IEnumerable<Transaction> transactions, DateOnly month)
        => Forecast(transactions, Array.Empty<Account>(), month).ExpectedExpense;

    /// <summary>
    /// Explainable weighted forecast of next month's income, expenses and expected balance.
    /// The method never returns a guaranteed value and reports how much history was used.
    /// </summary>
    public static ForecastResult Forecast(
        IEnumerable<Transaction> transactions,
        IEnumerable<Account> accounts,
        DateOnly month)
    {
        var list = transactions as IReadOnlyCollection<Transaction> ?? transactions.ToList();
        decimal weightedIncome = 0;
        decimal weightedExpense = 0;
        decimal weightSum = 0;
        var monthsUsed = 0;

        for (var i = 0; i < ForecastWeights.Length; i++)
        {
            var summary = Summarize(list, MonthStart(month).AddMonths(-(i + 1)));
            if (summary.Income <= 0 && summary.Expense <= 0)
            {
                continue;
            }

            monthsUsed++;
            weightedIncome += summary.Income * ForecastWeights[i];
            weightedExpense += summary.Expense * ForecastWeights[i];
            weightSum += ForecastWeights[i];
        }

        decimal expectedIncome;
        decimal expectedExpense;
        string note;

        if (weightSum <= 0)
        {
            var current = Summarize(list, month);
            expectedIncome = current.Income;
            expectedExpense = current.Expense;
            note = "Not enough completed months yet. This is a rough estimate based on the current month.";
        }
        else
        {
            expectedIncome = Math.Round(weightedIncome / weightSum, 2);
            expectedExpense = Math.Round(weightedExpense / weightSum, 2);
            note = monthsUsed switch
            {
                >= 3 => "Based on the last three months. Forecasts are estimates, not guarantees.",
                2 => "Based on two months of history. Forecast confidence is limited.",
                _ => "Based on a single month of history. Treat this as a rough indicator."
            };
        }

        var projectedBalance = TotalBalance(accounts, list) + expectedIncome - expectedExpense;
        var shortfall = Math.Max(0, -projectedBalance);
        var confidence = monthsUsed switch
        {
            >= 3 => ForecastConfidence.High,
            2 => ForecastConfidence.Medium,
            _ => ForecastConfidence.Low
        };

        return new ForecastResult(
            expectedIncome,
            expectedExpense,
            expectedIncome - expectedExpense,
            projectedBalance,
            shortfall,
            monthsUsed,
            confidence,
            note);
    }

    /// <summary>
    /// Documented 100-point financial health score:
    /// savings 30, expense control 15, budget adherence 20, spending consistency 10,
    /// goal progress 10, emergency buffer 15.
    /// </summary>
    public static HealthBreakdown CalculateHealth(
        IEnumerable<Transaction> transactions,
        IEnumerable<Budget> budgets,
        IEnumerable<SavingsGoal> goals,
        IEnumerable<Account> accounts,
        DateOnly month)
    {
        var transactionList = transactions as IReadOnlyCollection<Transaction> ?? transactions.ToList();
        var summary = Summarize(transactionList, month);
        var balance = TotalBalance(accounts, transactionList);
        var budgetUsages = BuildBudgetUsages(budgets, transactionList, month);
        var goalList = goals.ToList();

        var savingsScore = summary.Income > 0
            ? (int)Math.Round(Math.Clamp(summary.SavingsRate / 0.25, 0, 1) * 30)
            : 0;

        var expenseRatio = summary.Income > 0 ? (double)(summary.Expense / summary.Income) : 1;
        var expenseScore = summary.Income > 0
            ? (int)Math.Round(Math.Clamp(1 - expenseRatio, 0, 1) * 15)
            : 0;

        var budgetScore = budgetUsages.Count == 0
            ? 10
            : (int)Math.Round(budgetUsages.Count(b => !b.IsOver) / (double)budgetUsages.Count * 20);

        var recentExpenses = MonthlyTrend(transactionList, month, 3)
            .Select(p => (double)p.Expense)
            .Where(value => value > 0)
            .ToList();
        var consistencyScore = 5;
        var consistencyCv = 0d;
        if (recentExpenses.Count >= 2)
        {
            var mean = recentExpenses.Average();
            var variance = recentExpenses.Sum(value => Math.Pow(value - mean, 2)) / recentExpenses.Count;
            consistencyCv = mean <= 0 ? 0 : Math.Sqrt(variance) / mean;
            consistencyScore = (int)Math.Round(Math.Clamp(1 - (consistencyCv / 0.5), 0, 1) * 10);
        }

        var goalProgress = goalList
            .Select(g => g.TargetAmount <= 0 ? 0d : Math.Clamp((double)(g.SavedAmount / g.TargetAmount), 0, 1))
            .DefaultIfEmpty(0)
            .Average();
        var goalScore = goalList.Count == 0 ? 5 : (int)Math.Round(goalProgress * 10);

        var monthlyExpenses = summary.Expense > 0
            ? summary.Expense
            : (decimal)(recentExpenses.Count > 0 ? recentExpenses.Average() : 0);
        var bufferMonths = monthlyExpenses <= 0 ? 0 : (double)(balance / monthlyExpenses);
        var bufferScore = monthlyExpenses <= 0
            ? 7
            : (int)Math.Round(Math.Clamp(bufferMonths / 3, 0, 1) * 15);

        var components = new List<HealthComponent>
        {
            new(
                "savings",
                "Savings rate",
                savingsScore,
                30,
                summary.Income > 0
                    ? $"{Percent(summary.SavingsRate)} of income kept this month. Full points at 25%."
                    : "No income recorded this month."),
            new(
                "expense",
                "Expense control",
                expenseScore,
                15,
                summary.Income > 0
                    ? $"Expenses are {Percent(expenseRatio)} of income. Lower is better."
                    : "Needs income to judge expense pressure."),
            new(
                "budgets",
                "Budget adherence",
                budgetScore,
                20,
                budgetUsages.Count == 0
                    ? "No budgets yet. A neutral score is used."
                    : $"{budgetUsages.Count(b => !b.IsOver)} of {budgetUsages.Count} budgets on track."),
            new(
                "consistency",
                "Spending consistency",
                consistencyScore,
                10,
                recentExpenses.Count < 2
                    ? "Not enough monthly history yet."
                    : $"Month-to-month variation is {Percent(consistencyCv)}. Lower variation scores higher."),
            new(
                "goals",
                "Goal progress",
                goalScore,
                10,
                goalList.Count == 0
                    ? "No savings goals yet. A neutral score is used."
                    : $"Average goal progress is {Percent(goalProgress)}."),
            new(
                "buffer",
                "Emergency buffer",
                bufferScore,
                15,
                monthlyExpenses <= 0
                    ? "No expenses recorded yet."
                    : $"Balance covers {bufferMonths:0.0} months of average spending. Target: 3 months.")
        };

        var score = components.Sum(c => c.Score);
        var summaryText = score switch
        {
            >= 80 => "Your finances are in excellent shape. Keep protecting your savings.",
            >= 65 => "A strong month. A little more consistency can push the score higher.",
            >= 50 => "A stable position with room to improve savings or budget control.",
            >= 35 => "Some pressure is visible. Review budgets, expenses and your buffer.",
            _ => "Financial pressure is high. Focus on essentials, budgets and rebuilding a buffer."
        };

        return new HealthBreakdown(score, components, summaryText);
    }

    public static IReadOnlyList<Anomaly> DetectAnomalies(
        IEnumerable<Transaction> transactions,
        DateOnly month,
        int historyMonths = 6)
    {
        var list = transactions as IReadOnlyCollection<Transaction> ?? transactions.ToList();
        var target = MonthStart(month);
        var current = list
            .Where(t => t.Type == TransactionType.Expense && MonthStart(t.Date) == target)
            .ToList();
        if (current.Count == 0 || historyMonths <= 0)
        {
            return Array.Empty<Anomaly>();
        }

        var anomalies = new List<Anomaly>();
        var currentByCategory = current
            .GroupBy(t => t.CategoryId)
            .ToDictionary(g => g.Key, g => g.Sum(t => t.Amount));

        foreach (var categoryGroup in current.GroupBy(t => t.CategoryId))
        {
            var category = categoryGroup.First().Category;
            if (category is null)
            {
                continue;
            }

            var monthlyTotals = new List<double>();
            for (var offset = 1; offset <= historyMonths; offset++)
            {
                var previousMonth = target.AddMonths(-offset);
                var total = list
                    .Where(t => t.Type == TransactionType.Expense
                                && t.CategoryId == categoryGroup.Key
                                && MonthStart(t.Date) == previousMonth)
                    .Sum(t => t.Amount);

                if (total > 0)
                {
                    monthlyTotals.Add((double)total);
                }
            }

            if (monthlyTotals.Count < 3)
            {
                continue;
            }

            var mean = monthlyTotals.Average();
            var std = StandardDeviation(monthlyTotals, mean);
            var currentAmount = (double)currentByCategory.GetValueOrDefault(categoryGroup.Key);
            var threshold = Math.Max(mean + (2 * std), mean * 1.5);
            var relativeIncrease = mean <= 0 ? 0 : (currentAmount - mean) / mean;

            if (currentAmount > threshold && currentAmount - mean >= 200 && relativeIncrease >= 0.35)
            {
                anomalies.Add(new Anomaly(
                    $"{category.Name} spending is unusually high",
                    $"{Money((decimal)currentAmount)} this month versus a typical {Money((decimal)mean)} " +
                    $"({Percent(relativeIncrease)} higher). Based on {monthlyTotals.Count} previous months.",
                    AnomalySeverity.Warning,
                    target,
                    (decimal)currentAmount,
                    category.Name));
            }
        }

        var largeTransactionAnomalies = new List<Anomaly>();
        foreach (var transaction in current)
        {
            var category = transaction.Category;
            if (category is null)
            {
                continue;
            }

            var history = list
                .Where(t => t.Type == TransactionType.Expense
                            && t.CategoryId == transaction.CategoryId
                            && t.Date < target
                            && t.Date >= target.AddMonths(-historyMonths))
                .Select(t => (double)t.Amount)
                .ToList();

            if (history.Count < 8)
            {
                continue;
            }

            var mean = history.Average();
            var median = Median(history);
            var std = StandardDeviation(history, mean);
            var amount = (double)transaction.Amount;

            if (std > 0 && amount > mean + (2.5 * std) && amount > median * 2 && amount >= 300)
            {
                var label = string.IsNullOrWhiteSpace(transaction.Note) ? category.Name : transaction.Note;
                largeTransactionAnomalies.Add(new Anomaly(
                    "Unusually large expense",
                    $"'{label}' at {Money(transaction.Amount)} is well above your typical {category.Name} expense " +
                    $"of about {Money((decimal)median)}.",
                    AnomalySeverity.Info,
                    transaction.Date,
                    transaction.Amount,
                    category.Name));
            }
        }

        anomalies.AddRange(largeTransactionAnomalies
            .OrderByDescending(a => a.Amount)
            .Take(2));

        return anomalies
            .OrderByDescending(a => a.Severity)
            .ThenByDescending(a => a.Amount)
            .Take(3)
            .ToList();
    }

    public static IReadOnlyList<RecurringObligation> DetectRecurringObligations(
        IEnumerable<Transaction> transactions,
        DateOnly asOf,
        int lookaheadDays = 45)
    {
        var list = transactions as IReadOnlyCollection<Transaction> ?? transactions.ToList();
        var groups = list
            .Where(t => t.Type == TransactionType.Expense && !string.IsNullOrWhiteSpace(t.Note))
            .GroupBy(t => t.Note.Trim().ToLowerInvariant())
            .ToList();

        var result = new List<RecurringObligation>();

        foreach (var group in groups)
        {
            var entries = group.OrderBy(t => t.Date).ToList();
            if (entries.Count < 3)
            {
                continue;
            }

            var distinctMonths = entries.Select(t => MonthStart(t.Date)).Distinct().Count();
            if (distinctMonths < 3)
            {
                continue;
            }

            var intervals = new List<double>();
            for (var i = 1; i < entries.Count; i++)
            {
                intervals.Add((entries[i].Date.DayNumber - entries[i - 1].Date.DayNumber));
            }

            if (intervals.Count == 0)
            {
                continue;
            }

            var averageInterval = intervals.Average();
            if (averageInterval is < 24 or > 40)
            {
                continue;
            }

            var amounts = entries.Select(t => t.Amount).ToList();
            var median = Median(amounts.Select(a => (double)a).ToList());
            var consistent = amounts.Count(a => (double)a >= median * 0.7 && (double)a <= median * 1.3) >= 2;
            if (!consistent)
            {
                continue;
            }

            var averageDay = entries.Average(t => t.Date.Day);
            var last = entries[^1].Date;
            var next = NextMonthlyDate(last, (int)Math.Round(averageDay), asOf);
            if (next > asOf.AddDays(lookaheadDays))
            {
                continue;
            }

            var latest = entries[^1];
            var category = latest.Category;
            result.Add(new RecurringObligation(
                latest.Note,
                category?.Name ?? "Recurring",
                category?.Icon ?? "🔁",
                Math.Round((decimal)median, 2),
                next,
                entries.Count));
        }

        return result
            .OrderBy(o => o.NextDue)
            .Take(3)
            .ToList();
    }

    /// <summary>
    /// What-if simulator. No database writes. Additional savings is reported separately
    /// because it reallocates money rather than changing net worth.
    /// </summary>
    public static SimulationResult Simulate(
        IEnumerable<Account> accounts,
        IEnumerable<Transaction> transactions,
        IEnumerable<SavingsGoal> goals,
        DateOnly month,
        SimulationInput input)
    {
        var list = transactions as IReadOnlyCollection<Transaction> ?? transactions.ToList();
        var accountList = accounts as IReadOnlyCollection<Account> ?? accounts.ToList();
        var months = MonthlyTrend(list, month, 3).ToList();
        var active = months.Where(p => p.Income > 0 || p.Expense > 0).ToList();
        var baseIncome = active.Count == 0 ? 0 : Math.Round(active.Average(p => p.Income), 2);
        var baseExpense = active.Count == 0 ? 0 : Math.Round(active.Average(p => p.Expense), 2);

        var reduction = 0m;
        if (input.CategoryId is { } categoryId && input.CategoryReductionPercent > 0)
        {
            var categoryAverage = active.Count == 0
                ? 0
                : active.Average(p => list
                    .Where(t => t.Type == TransactionType.Expense
                                && t.CategoryId == categoryId
                                && MonthStart(t.Date) == p.Month)
                    .Sum(t => t.Amount));

            reduction = categoryAverage * Math.Clamp(input.CategoryReductionPercent, 0, 100) / 100m;
        }

        var horizon = Math.Clamp(input.HorizonMonths, 1, 24);
        var scenarioExpense = Math.Max(0, baseExpense - reduction + Math.Max(0, input.RecurringExpenseIncrease));
        var baselineSavings = baseIncome - baseExpense;
        var scenarioSavings = baseIncome - scenarioExpense;
        var currentBalance = TotalBalance(accountList, list);
        var projectedCash = currentBalance + (scenarioSavings * horizon) - Math.Max(0, input.OneTimePurchase);
        var additionalSaved = Math.Max(0, input.AdditionalMonthlySavings) * horizon;
        var savingsRate = baseIncome > 0 ? scenarioSavings / baseIncome : 0;

        var nextGoal = goals
            .Where(g => !g.IsCompleted)
            .OrderBy(g => g.Deadline ?? DateOnly.MaxValue)
            .ThenBy(g => g.Id)
            .FirstOrDefault();

        var capacity = Math.Max(0, scenarioSavings) + Math.Max(0, input.AdditionalMonthlySavings);
        var monthsToGoal = 0;
        if (nextGoal is not null && capacity > 0)
        {
            var remaining = Math.Max(0, nextGoal.TargetAmount - nextGoal.SavedAmount);
            monthsToGoal = (int)Math.Ceiling(remaining / capacity);
        }

        var bufferMonths = scenarioExpense > 0 ? projectedCash / scenarioExpense : 0;

        return new SimulationResult(
            baseIncome,
            baseExpense,
            scenarioExpense,
            baselineSavings,
            scenarioSavings,
            Math.Round(projectedCash, 2),
            Math.Round(additionalSaved, 2),
            savingsRate,
            Math.Max(0, -projectedCash),
            monthsToGoal,
            nextGoal?.Name,
            Math.Round(bufferMonths, 1),
            active.Count);
    }

    /// <summary>Rule-based insights. Fully local and testable.</summary>
    public static IReadOnlyList<Insight> BuildInsights(
        IEnumerable<Transaction> transactions,
        IEnumerable<Budget> budgets,
        IEnumerable<SavingsGoal> goals,
        IEnumerable<Account> accounts,
        DateOnly month)
    {
        var list = transactions as IReadOnlyCollection<Transaction> ?? transactions.ToList();
        var current = Summarize(list, month);
        var previousMonth = MonthStart(month).AddMonths(-1);
        var budgetUsages = BuildBudgetUsages(budgets, list, month);
        var goalList = goals.ToList();
        var insights = new List<Insight>();

        if (current.Income <= 0)
        {
            insights.Add(new Insight(
                "No income yet",
                "Add your income for this month to unlock savings insights.",
                InsightKind.Info));
        }
        else if (current.SavingsRate >= 0.20)
        {
            insights.Add(new Insight(
                "Strong savings rate",
                $"You kept {Percent(current.SavingsRate)} of your income this month. Keep it up.",
                InsightKind.Positive));
        }
        else if (current.SavingsRate < 0)
        {
            insights.Add(new Insight(
                "Spending exceeds income",
                "Your expenses are higher than your income this month. Review discretionary categories.",
                InsightKind.Warning));
        }

        var overBudget = budgetUsages.Where(b => b.IsOver).ToList();
        if (overBudget.Count > 0)
        {
            var names = string.Join(", ", overBudget.Take(3).Select(b => b.CategoryName));
            insights.Add(new Insight(
                $"{overBudget.Count} budget{(overBudget.Count == 1 ? string.Empty : "s")} exceeded",
                $"Over budget in {names}.",
                InsightKind.Warning));
        }

        var categories = CategoryBreakdown(list, month);
        if (categories.Count > 0 && categories[0].Share >= 0.35)
        {
            insights.Add(new Insight(
                $"{categories[0].Name} takes the lead",
                $"{categories[0].Name} accounts for {Percent(categories[0].Share)} of this month's expenses.",
                InsightKind.Info));
        }

        var previousCategories = CategoryBreakdown(list, previousMonth)
            .ToDictionary(c => c.CategoryId);

        foreach (var category in categories.Take(4))
        {
            if (!previousCategories.TryGetValue(category.CategoryId, out var previous) || previous.Amount < 100)
            {
                continue;
            }

            if (category.Amount > previous.Amount * 1.2m)
            {
                var change = (category.Amount - previous.Amount) / previous.Amount;
                insights.Add(new Insight(
                    $"{category.Name} is trending up",
                    $"Spending is {Percent((double)change)} higher than last month ({Money(category.Amount)} vs {Money(previous.Amount)}).",
                    InsightKind.Warning));
                break;
            }
        }

        foreach (var anomaly in DetectAnomalies(list, month).Take(2))
        {
            insights.Add(new Insight(
                anomaly.Title,
                anomaly.Message,
                anomaly.Severity == AnomalySeverity.Warning ? InsightKind.Warning : InsightKind.Info));
        }

        var forecast = Forecast(list, accounts, month);
        insights.Add(new Insight(
            forecast.Confidence == ForecastConfidence.Low ? "Forecast needs more history" : "Next month forecast",
            forecast.Confidence == ForecastConfidence.Low
                ? forecast.Note
                : $"Expected income {Money(forecast.ExpectedIncome)} and expenses {Money(forecast.ExpectedExpense)}. {forecast.Note}",
            InsightKind.Info));

        var nearGoal = goalList
            .Where(g => g.TargetAmount > 0 && g.SavedAmount < g.TargetAmount)
            .OrderByDescending(g => g.SavedAmount / g.TargetAmount)
            .FirstOrDefault(g => g.SavedAmount / g.TargetAmount >= 0.8m);

        if (nearGoal is not null)
        {
            insights.Add(new Insight(
                "Goal almost reached",
                $"{nearGoal.Name} is {Percent((double)(nearGoal.SavedAmount / nearGoal.TargetAmount))} funded. You're close.",
                InsightKind.Positive));
        }

        var upcoming = DetectRecurringObligations(list, month).FirstOrDefault();
        if (upcoming is not null)
        {
            insights.Add(new Insight(
                "Upcoming obligation",
                $"{upcoming.Name} for about {Money(upcoming.Amount)} is expected around {upcoming.NextDue:dd MMM}.",
                InsightKind.Info));
        }

        return insights
            .GroupBy(i => i.Title)
            .Select(g => g.First())
            .OrderByDescending(i => i.Kind == InsightKind.Warning)
            .ThenByDescending(i => i.Kind == InsightKind.Positive)
            .Take(6)
            .ToList();
    }

    private static DateOnly NextMonthlyDate(DateOnly last, int day, DateOnly asOf)
    {
        var candidate = new DateOnly(last.Year, last.Month, 1).AddMonths(1);
        while (true)
        {
            var daysInMonth = DateTime.DaysInMonth(candidate.Year, candidate.Month);
            var due = new DateOnly(candidate.Year, candidate.Month, Math.Clamp(day, 1, daysInMonth));
            if (due > asOf)
            {
                return due;
            }

            candidate = candidate.AddMonths(1);
        }
    }

    private static double StandardDeviation(IReadOnlyList<double> values, double mean)
    {
        if (values.Count == 0)
        {
            return 0;
        }

        var variance = values.Sum(value => Math.Pow(value - mean, 2)) / values.Count;
        return Math.Sqrt(variance);
    }

    private static double Median(IReadOnlyList<double> values)
    {
        if (values.Count == 0)
        {
            return 0;
        }

        var sorted = values.OrderBy(v => v).ToList();
        var middle = sorted.Count / 2;
        return sorted.Count % 2 == 0
            ? (sorted[middle - 1] + sorted[middle]) / 2
            : sorted[middle];
    }

    private static string Money(decimal amount) => amount.ToString("N0", Culture) + " DH";

    private static string Percent(double ratio) => ratio.ToString("P0", Culture);
}
