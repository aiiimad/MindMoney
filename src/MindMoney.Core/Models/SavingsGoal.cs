using System.ComponentModel.DataAnnotations.Schema;

namespace MindMoney.Core.Models;

public sealed class SavingsGoal
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal TargetAmount { get; set; }

    /// <summary>
    /// Cached sum of <see cref="Contributions"/>. The contribution ledger is the source of
    /// truth; the repository keeps this column in sync inside the same transaction so that
    /// aggregate queries stay cheap. Never edit it from the UI.
    /// </summary>
    public decimal SavedAmount { get; set; }

    public DateOnly? Deadline { get; set; }
    public string Icon { get; set; } = "🎯";
    public string Color { get; set; } = "#00D4A4";

    public List<GoalContribution> Contributions { get; set; } = new();

    [NotMapped]
    public bool IsCompleted => TargetAmount > 0 && SavedAmount >= TargetAmount;

    [NotMapped]
    public double Progress => TargetAmount <= 0 ? 0 : Math.Clamp((double)(SavedAmount / TargetAmount), 0, 1);
}
