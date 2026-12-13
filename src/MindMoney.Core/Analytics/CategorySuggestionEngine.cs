using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using MindMoney.Core.Models;

namespace MindMoney.Core.Analytics;

public sealed record CategorySuggestion(
    int CategoryId,
    string CategoryName,
    string Reason,
    double Confidence);

/// <summary>
/// Transparent, rule-based categorization. Rules are plain keyword lists; the best matching
/// rule wins and the matched keyword is reported so the user can understand the suggestion.
/// No model, no remote call and no hidden scoring.
/// </summary>
public static class CategorySuggestionEngine
{
    private sealed record Rule(string Category, TransactionType Type, string[] Keywords);

    private static readonly Rule[] Rules =
    {
        new("Salary", TransactionType.Income, new[] { "salary", "payroll", "salaire", "paie", "wage", "salaire mensuel" }),
        new("Freelance", TransactionType.Income, new[] { "freelance", "invoice", "facture", "mission", "consulting", "client" }),
        new("Rent", TransactionType.Expense, new[] { "rent", "loyer", "landlord", "housing", "apartment", "appartement" }),
        new("Groceries", TransactionType.Expense, new[] { "groceries", "grocery", "supermarket", "carrefour", "marjane", "bim", "courses", "epicerie", "alimentation", "food shopping" }),
        new("Dining", TransactionType.Expense, new[] { "restaurant", "dinner", "lunch", "coffee", "cafe", "café", "pizza", "burger", "takeaway", "delivery", "glovo", "uber eats" }),
        new("Transport", TransactionType.Expense, new[] { "fuel", "essence", "gas", "taxi", "uber", "careem", "train", "bus", "tram", "parking", "transport", "car wash", "lavage" }),
        new("Utilities", TransactionType.Expense, new[] { "electricity", "electricite", "électricité", "water", "eau", "internet", "wifi", "phone", "telephone", "téléphone", "utility", "bill", "facture" }),
        new("Shopping", TransactionType.Expense, new[] { "shopping", "clothes", "clothing", "fashion", "zara", "h&m", "amazon", "electronics", "laptop", "phone purchase", "household" }),
        new("Entertainment", TransactionType.Expense, new[] { "cinema", "movie", "netflix", "spotify", "game", "gaming", "concert", "streaming", "entertainment", "loisir" }),
        new("Health", TransactionType.Expense, new[] { "pharmacy", "pharmacie", "doctor", "medecin", "médecin", "hospital", "hopital", "hôpital", "dentist", "health", "sante", "santé", "medicine" }),
        new("Education", TransactionType.Expense, new[] { "course", "cours", "school", "ecole", "école", "university", "universite", "université", "book", "livre", "tuition", "formation", "udemy" })
    };

    public static CategorySuggestion? Suggest(
        string? note,
        TransactionType type,
        IEnumerable<Category> categories)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            return null;
        }

        var categoryList = categories.ToList();
        var normalized = Normalize(note);
        var tokens = " " + Regex.Replace(normalized, "[^a-z0-9]+", " ") + " ";

        string? bestKeyword = null;
        Rule? bestRule = null;

        foreach (var rule in Rules.Where(r => r.Type == type))
        {
            foreach (var keyword in rule.Keywords)
            {
                var normalizedKeyword = Normalize(keyword);
                var exact = tokens.Contains(" " + normalizedKeyword + " ", StringComparison.Ordinal);
                var partial = normalizedKeyword.Length >= 5 && normalized.Contains(normalizedKeyword, StringComparison.Ordinal);
                if (!exact && !partial)
                {
                    continue;
                }

                if (bestKeyword is null || normalizedKeyword.Length > bestKeyword.Length)
                {
                    bestKeyword = normalizedKeyword;
                    bestRule = rule;
                }
            }
        }

        if (bestRule is null || bestKeyword is null)
        {
            return null;
        }

        var category = categoryList.FirstOrDefault(c =>
            c.Type == type &&
            string.Equals(c.Name, bestRule.Category, StringComparison.OrdinalIgnoreCase));
        if (category is null)
        {
            return null;
        }

        var confidence = bestKeyword.Length >= 6 ? 0.92 : 0.78;
        return new CategorySuggestion(
            category.Id,
            category.Name,
            $"Matched the keyword \"{bestKeyword}\" in your note.",
            confidence);
    }

    private static string Normalize(string value)
    {
        var decomposed = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
