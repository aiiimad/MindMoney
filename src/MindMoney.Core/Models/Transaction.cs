using System.ComponentModel.DataAnnotations.Schema;

namespace MindMoney.Core.Models;

public sealed class Transaction
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public DateOnly Date { get; set; }
    public decimal Amount { get; set; }
    public TransactionType Type { get; set; }
    public string Note { get; set; } = string.Empty;

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public int AccountId { get; set; }
    public Account? Account { get; set; }

    [NotMapped]
    public decimal SignedAmount => Type == TransactionType.Income ? Amount : -Amount;
}
