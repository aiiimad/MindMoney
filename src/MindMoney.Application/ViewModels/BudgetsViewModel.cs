using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindMoney.Application.Common;
using MindMoney.Application.Services;
using MindMoney.Core.Analytics;
using MindMoney.Core.Contracts;
using MindMoney.Core.Models;

namespace MindMoney.Application.ViewModels;

public sealed partial class BudgetsViewModel : PageViewModel
{
    private readonly IFinanceRepository _repository;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly List<BudgetUsage> _usages = new();
    private DateOnly _month;
    private int _editingId;

    public BudgetsViewModel(IFinanceRepository repository, IDialogService dialogs, IToastService toast)
    {
        _repository = repository;
        _dialogs = dialogs;
        _toast = toast;
        _month = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);
    }

    public ObservableCollection<BudgetItem> Budgets { get; } = new();
    public ObservableCollection<BudgetHistoryItem> History { get; } = new();
    public ObservableCollection<Category> ExpenseCategories { get; } = new();

    [ObservableProperty]
    private string _monthLabel = string.Empty;

    [ObservableProperty]
    private string _totalBudgetText = "—";

    [ObservableProperty]
    private string _totalSpentText = "—";

    [ObservableProperty]
    private string _remainingText = "—";

    [ObservableProperty]
    private double _overallPercent;

    [ObservableProperty]
    private string _overallPercentText = string.Empty;

    [ObservableProperty]
    private string _summaryText = string.Empty;

    [ObservableProperty]
    private string _warningText = string.Empty;

    [ObservableProperty]
    private int _overBudgetCount;

    [ObservableProperty]
    private bool _hasBudgets;

    [ObservableProperty]
    private bool _hasHistory;

    [ObservableProperty]
    private bool _hasWarnings;

    [ObservableProperty]
    private bool _isEditorOpen;

    [ObservableProperty]
    private string _editorTitle = "New budget";

    [ObservableProperty]
    private Category? _selectedCategory;

    [ObservableProperty]
    private string _amountText = string.Empty;

    [ObservableProperty]
    private string _editorError = string.Empty;

    public bool CanGoNext => _month < new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);

    public override async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            var categories = await _repository.GetCategoriesAsync();
            var budgets = await _repository.GetBudgetsAsync(_month);
            var transactions = await _repository.GetTransactionsAsync();
            var historyBudgets = await _repository.GetBudgetsAsync(_month.AddMonths(-5), _month);

            ExpenseCategories.Clear();
            foreach (var category in categories.Where(c => c.Type == TransactionType.Expense))
            {
                ExpenseCategories.Add(category);
            }

            var usages = FinancialAnalytics.BuildBudgetUsages(budgets, transactions, _month);
            _usages.Clear();
            _usages.AddRange(usages);

            Budgets.Clear();
            foreach (var usage in usages)
            {
                Budgets.Add(ItemFactory.Budget(usage));
            }

            var totalBudget = usages.Sum(u => u.Limit);
            var totalSpent = usages.Sum(u => u.Spent);
            var ratio = totalBudget <= 0 ? 0 : (double)(totalSpent / totalBudget);

            MonthLabel = MoneyFormat.Month(_month);
            TotalBudgetText = MoneyFormat.Dh(totalBudget, false);
            TotalSpentText = MoneyFormat.Dh(totalSpent, false);
            RemainingText = MoneyFormat.SignedDh(totalBudget - totalSpent);
            OverallPercent = Math.Clamp(ratio * 100, 0, 100);
            OverallPercentText = MoneyFormat.Percent(ratio);
            HasBudgets = usages.Count > 0;

            OverBudgetCount = usages.Count(u => u.IsOver);
            HasWarnings = OverBudgetCount > 0;
            WarningText = OverBudgetCount == 0
                ? "No category is over budget."
                : $"{OverBudgetCount} category{(OverBudgetCount == 1 ? " is" : "ies are")} over budget this month.";

            var onTrack = usages.Count(u => !u.IsOver);
            SummaryText = usages.Count == 0
                ? "No budgets for this month yet. Set a limit or copy last month's plan."
                : $"{onTrack} of {usages.Count} categories on track · {MoneyFormat.Dh(totalSpent, false)} spent";

            History.Clear();
            for (var offset = 5; offset >= 0; offset--)
            {
                var historyMonth = _month.AddMonths(-offset);
                var monthBudgets = historyBudgets.Where(b => FinancialAnalytics.MonthStart(b.Month) == historyMonth).ToList();
                if (monthBudgets.Count == 0)
                {
                    continue;
                }

                var monthUsages = FinancialAnalytics.BuildBudgetUsages(monthBudgets, transactions, historyMonth);
                if (monthUsages.Count == 0)
                {
                    continue;
                }

                History.Add(ItemFactory.BudgetHistory(
                    historyMonth,
                    monthUsages.Sum(u => u.Limit),
                    monthUsages.Sum(u => u.Spent)));
            }

            HasHistory = History.Count > 0;

            if (SelectedCategory is null)
            {
                SelectedCategory = ExpenseCategories.FirstOrDefault();
            }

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
    private async Task PreviousMonthAsync()
    {
        _month = _month.AddMonths(-1);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task NextMonthAsync()
    {
        var current = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);
        var next = _month.AddMonths(1);
        _month = next > current ? current : next;
        await LoadAsync();
    }

    [RelayCommand]
    private void OpenNewEditor()
    {
        _editingId = 0;
        EditorTitle = "New budget";
        EditorError = string.Empty;
        AmountText = string.Empty;

        var used = Budgets.Select(b => b.CategoryId).ToHashSet();
        SelectedCategory = ExpenseCategories.FirstOrDefault(c => !used.Contains(c.Id))
            ?? ExpenseCategories.FirstOrDefault();

        IsEditorOpen = true;
    }

    [RelayCommand]
    private void Edit(BudgetItem? item)
    {
        if (item is null)
        {
            return;
        }

        _editingId = item.Id;
        EditorTitle = "Edit budget";
        EditorError = string.Empty;
        SelectedCategory = ExpenseCategories.FirstOrDefault(c => c.Id == item.CategoryId)
            ?? ExpenseCategories.FirstOrDefault();
        AmountText = item.Limit.ToString("0.##");
        IsEditorOpen = true;
    }

    [RelayCommand]
    private async Task DeleteAsync(BudgetItem? item)
    {
        if (item is null)
        {
            return;
        }

        if (!_dialogs.Confirm("Delete budget", $"Remove the {item.CategoryName} budget for {MonthLabel}?"))
        {
            return;
        }

        try
        {
            await _repository.DeleteBudgetAsync(item.Id);
            _toast.Show("Budget deleted", $"{item.CategoryName} is no longer budgeted for {MonthLabel}.");
            await LoadAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            _dialogs.ShowError("Budget not deleted", ex.Message);
        }
    }

    [RelayCommand]
    private async Task CopyPreviousMonthAsync()
    {
        try
        {
            var previous = await _repository.GetBudgetsAsync(_month.AddMonths(-1));
            if (previous.Count == 0)
            {
                _toast.Show("Nothing to copy", "The previous month has no budgets.", ToastKind.Info);
                return;
            }

            var currentIds = _usages.Select(u => u.CategoryId).ToHashSet();
            var copies = previous.Where(b => !currentIds.Contains(b.CategoryId)).ToList();
            if (copies.Count == 0)
            {
                _toast.Show("Already up to date", "Every previous budget already exists this month.", ToastKind.Info);
                return;
            }

            foreach (var budget in copies)
            {
                await _repository.SaveBudgetAsync(new Budget
                {
                    CategoryId = budget.CategoryId,
                    Month = _month,
                    Limit = budget.Limit
                });
            }

            _toast.Show("Budgets copied", $"{copies.Count} budget{(copies.Count == 1 ? string.Empty : "s")} carried forward.");
            await LoadAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            _dialogs.ShowError("Could not copy budgets", ex.Message);
        }
    }

    [RelayCommand]
    private void CancelEditor()
    {
        IsEditorOpen = false;
        EditorError = string.Empty;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        EditorError = string.Empty;

        if (SelectedCategory is null)
        {
            EditorError = "Choose a category.";
            return;
        }

        if (!InputParsing.TryAmount(AmountText, out var limit))
        {
            EditorError = "Enter a monthly limit greater than zero.";
            return;
        }

        try
        {
            await _repository.SaveBudgetAsync(new Budget
            {
                Id = _editingId,
                CategoryId = SelectedCategory.Id,
                Month = _month,
                Limit = limit
            });

            IsEditorOpen = false;
            _toast.Show("Budget saved", $"{SelectedCategory.Name} · {MoneyFormat.Dh(limit, false)} for {MonthLabel}.");
            await LoadAsync();
        }
        catch (Exception ex)
        {
            EditorError = ex.Message;
        }
    }
}
