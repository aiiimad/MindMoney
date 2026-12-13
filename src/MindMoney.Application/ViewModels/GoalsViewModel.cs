using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindMoney.Application.Common;
using MindMoney.Application.Services;
using MindMoney.Core.Contracts;
using MindMoney.Core.Models;

namespace MindMoney.Application.ViewModels;

public sealed partial class GoalsViewModel : PageViewModel
{
    private static readonly string[] Palette =
    {
        "#059669", "#0EA5E9", "#8B5CF6", "#F59E0B", "#EC4899", "#64748B"
    };

    private readonly IFinanceRepository _repository;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly List<SavingsGoal> _goals = new();
    private int _editingId;
    private int? _selectedGoalId;

    public GoalsViewModel(IFinanceRepository repository, IDialogService dialogs, IToastService toast)
    {
        _repository = repository;
        _dialogs = dialogs;
        _toast = toast;

        IconOptions = new ObservableCollection<GoalIconOption>
        {
            new("🎯"), new("🏠"), new("✈️"), new("🚗"), new("💻"),
            new("🎓"), new("💍"), new("🏖️"), new("🛟"), new("🖥️"), new("💰")
        };
    }

    public ObservableCollection<GoalItem> Goals { get; } = new();
    public ObservableCollection<ContributionItem> Contributions { get; } = new();
    public ObservableCollection<GoalIconOption> IconOptions { get; }

    [ObservableProperty]
    private string _savedTotalText = "—";

    [ObservableProperty]
    private string _targetTotalText = "—";

    [ObservableProperty]
    private string _overallPercentText = string.Empty;

    [ObservableProperty]
    private double _overallPercent;

    [ObservableProperty]
    private string _summaryText = string.Empty;

    [ObservableProperty]
    private bool _hasGoals;

    [ObservableProperty]
    private bool _isEditorOpen;

    [ObservableProperty]
    private string _editorTitle = "New savings goal";

    [ObservableProperty]
    private string _goalName = string.Empty;

    [ObservableProperty]
    private string _targetText = string.Empty;

    [ObservableProperty]
    private string _deadlineText = string.Empty;

    [ObservableProperty]
    private string _selectedIcon = "🎯";

    [ObservableProperty]
    private string _editorError = string.Empty;

    [ObservableProperty]
    private GoalItem? _selectedGoal;

    [ObservableProperty]
    private bool _hasSelectedGoal;

    [ObservableProperty]
    private string _selectedGoalName = string.Empty;

    [ObservableProperty]
    private string _selectedGoalProgressText = string.Empty;

    [ObservableProperty]
    private string _contributionAmountText = string.Empty;

    [ObservableProperty]
    private string _contributionDateText = DateTime.Today.ToString("yyyy-MM-dd");

    [ObservableProperty]
    private string _contributionNote = string.Empty;

    [ObservableProperty]
    private string _contributionError = string.Empty;

    [ObservableProperty]
    private bool _hasContributions;

    [ObservableProperty]
    private string _contributionSummaryText = string.Empty;

    public override async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = string.Empty;

        try
        {
            var goals = await _repository.GetGoalsAsync();
            _goals.Clear();
            _goals.AddRange(goals);

            Goals.Clear();
            foreach (var goal in _goals)
            {
                Goals.Add(ItemFactory.Goal(goal));
            }

            var saved = _goals.Sum(g => g.SavedAmount);
            var target = _goals.Sum(g => g.TargetAmount);
            var ratio = target <= 0 ? 0 : (double)(saved / target);
            var completed = _goals.Count(g => g.IsCompleted);

            SavedTotalText = MoneyFormat.Dh(saved, false);
            TargetTotalText = MoneyFormat.Dh(target, false);
            OverallPercent = Math.Clamp(ratio * 100, 0, 100);
            OverallPercentText = MoneyFormat.Percent(ratio);
            HasGoals = _goals.Count > 0;
            SummaryText = _goals.Count == 0
                ? "Create a goal and start putting money aside."
                : $"{completed} of {_goals.Count} goals completed · {MoneyFormat.Dh(Math.Max(0, target - saved), false)} to go";

            if (_selectedGoalId is { } selectedId)
            {
                var selected = _goals.FirstOrDefault(g => g.Id == selectedId);
                if (selected is null)
                {
                    ClearSelection();
                }
                else
                {
                    ApplySelection(selected);
                }
            }
            else if (_goals.Count > 0)
            {
                ApplySelection(_goals[0]);
            }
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
    private void OpenNewEditor()
    {
        _editingId = 0;
        EditorTitle = "New savings goal";
        EditorError = string.Empty;
        GoalName = string.Empty;
        TargetText = string.Empty;
        DeadlineText = string.Empty;
        SelectedIcon = "🎯";
        IsEditorOpen = true;
    }

    [RelayCommand]
    private void Edit(GoalItem? item)
    {
        if (item is null)
        {
            return;
        }

        var goal = _goals.FirstOrDefault(g => g.Id == item.Id);
        if (goal is null)
        {
            return;
        }

        _editingId = goal.Id;
        EditorTitle = "Edit savings goal";
        EditorError = string.Empty;
        GoalName = goal.Name;
        TargetText = goal.TargetAmount.ToString("0.##");
        DeadlineText = goal.Deadline?.ToString("yyyy-MM-dd") ?? string.Empty;
        SelectedIcon = goal.Icon;
        IsEditorOpen = true;
    }

    [RelayCommand]
    private void SelectGoal(GoalItem? item)
    {
        if (item is null)
        {
            return;
        }

        var goal = _goals.FirstOrDefault(g => g.Id == item.Id);
        if (goal is null)
        {
            return;
        }

        ApplySelection(goal);
    }

    [RelayCommand]
    private async Task DeleteAsync(GoalItem? item)
    {
        if (item is null)
        {
            return;
        }

        if (!_dialogs.Confirm(
                "Delete goal",
                $"Delete \"{item.Name}\" and its contribution history?\n\nThe money already spent is not affected; only this savings tracker is removed."))
        {
            return;
        }

        try
        {
            await _repository.DeleteGoalAsync(item.Id);
            if (_selectedGoalId == item.Id)
            {
                _selectedGoalId = null;
                ClearSelection();
            }

            _toast.Show("Goal deleted", $"{item.Name} was removed.");
            await LoadAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            _dialogs.ShowError("Goal not deleted", ex.Message);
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

        if (string.IsNullOrWhiteSpace(GoalName))
        {
            EditorError = "Give the goal a name.";
            return;
        }

        if (!InputParsing.TryAmount(TargetText, out var target))
        {
            EditorError = "Enter a target amount greater than zero.";
            return;
        }

        DateOnly? deadline = null;
        if (!string.IsNullOrWhiteSpace(DeadlineText))
        {
            if (!InputParsing.TryDate(DeadlineText, out var parsedDate))
            {
                EditorError = "Enter a deadline such as 2027-06-30, or leave it empty.";
                return;
            }

            deadline = parsedDate;
        }

        var existing = _goals.FirstOrDefault(g => g.Id == _editingId);

        try
        {
            var saved = await _repository.SaveGoalAsync(new SavingsGoal
            {
                Id = _editingId,
                Name = GoalName.Trim(),
                TargetAmount = target,
                Deadline = deadline,
                Icon = SelectedIcon,
                Color = existing?.Color ?? Palette[_goals.Count % Palette.Length]
            });

            _selectedGoalId = saved.Id;
            IsEditorOpen = false;
            _toast.Show("Goal saved", $"{GoalName.Trim()} is ready for contributions.");
            await LoadAsync();
        }
        catch (Exception ex)
        {
            EditorError = ex.Message;
        }
    }

    [RelayCommand]
    private void SelectIcon(string? icon)
    {
        if (!string.IsNullOrWhiteSpace(icon))
        {
            SelectedIcon = icon;
        }
    }

    [RelayCommand]
    private async Task AddContributionAsync()
    {
        ContributionError = string.Empty;

        if (SelectedGoal is null)
        {
            ContributionError = "Select a goal first.";
            return;
        }

        if (!InputParsing.TryAmount(ContributionAmountText, out var amount))
        {
            ContributionError = "Enter a contribution greater than zero.";
            return;
        }

        if (!InputParsing.TryDate(ContributionDateText, out var date))
        {
            ContributionError = "Enter a date such as 2026-12-12.";
            return;
        }

        try
        {
            await _repository.AddContributionAsync(new GoalContribution
            {
                GoalId = SelectedGoal.Id,
                Amount = amount,
                Date = date,
                Note = ContributionNote.Trim()
            });

            _selectedGoalId = SelectedGoal.Id;
            ContributionAmountText = string.Empty;
            ContributionNote = string.Empty;
            ContributionDateText = DateTime.Today.ToString("yyyy-MM-dd");
            _toast.Show("Contribution added", $"{MoneyFormat.Dh(amount)} added to {SelectedGoalName}.");
            await LoadAsync();
        }
        catch (Exception ex)
        {
            ContributionError = ex.Message;
        }
    }

    [RelayCommand]
    private async Task DeleteContributionAsync(ContributionItem? item)
    {
        if (item is null || SelectedGoal is null)
        {
            return;
        }

        if (!_dialogs.Confirm(
                "Delete contribution",
                $"Remove the {item.AmountText} contribution from {item.DateText}?\nThe goal progress will decrease."))
        {
            return;
        }

        try
        {
            await _repository.DeleteContributionAsync(item.Id);
            _toast.Show("Contribution removed", "Goal progress was updated.");
            await LoadAsync();
        }
        catch (Exception ex)
        {
            ContributionError = ex.Message;
            _dialogs.ShowError("Contribution not removed", ex.Message);
        }
    }

    private void ApplySelection(SavingsGoal goal)
    {
        _selectedGoalId = goal.Id;
        SelectedGoal = ItemFactory.Goal(goal);
        SelectedGoalName = goal.Name;
        SelectedGoalProgressText = $"{MoneyFormat.Dh(goal.SavedAmount, false)} of {MoneyFormat.Dh(goal.TargetAmount, false)} · {MoneyFormat.Percent(goal.Progress)}";
        HasSelectedGoal = true;

        Contributions.Clear();
        foreach (var contribution in goal.Contributions.OrderByDescending(c => c.Date).ThenByDescending(c => c.Id))
        {
            Contributions.Add(ItemFactory.Contribution(contribution));
        }

        HasContributions = Contributions.Count > 0;
        ContributionSummaryText = Contributions.Count == 0
            ? "No contributions yet. Add the first one to start the history."
            : $"{Contributions.Count} contribution{(Contributions.Count == 1 ? string.Empty : "s")} · newest first";

        if (string.IsNullOrWhiteSpace(ContributionDateText))
        {
            ContributionDateText = DateTime.Today.ToString("yyyy-MM-dd");
        }
    }

    private void ClearSelection()
    {
        SelectedGoal = null;
        SelectedGoalName = string.Empty;
        SelectedGoalProgressText = string.Empty;
        HasSelectedGoal = false;
        HasContributions = false;
        Contributions.Clear();
        ContributionSummaryText = string.Empty;
        _selectedGoalId = null;
    }
}
