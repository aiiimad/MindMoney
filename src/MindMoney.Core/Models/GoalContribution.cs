namespace MindMoney.Core.Models;

public sealed class GoalContribution
{
    public int Id { get; set; }
    public int UserId { get; set; }

    public int GoalId { get; set; }
    public SavingsGoal? Goal { get; set; }

    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public string Note { get; set; } = string.Empty;
}
