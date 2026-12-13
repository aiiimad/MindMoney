using System.Globalization;
using System.Net;
using System.Text;
using MindMoney.Core.Models;

namespace MindMoney.Application.Reporting;

/// <summary>Deterministic CSV and branded HTML export builders.</summary>
public static class ReportExporter
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public static string ToCsv(FinancialReport report)
    {
        var builder = new StringBuilder();
        void Row(params string?[] cells)
            => builder.AppendLine(string.Join(",", cells.Select(Cell)));

        Row("MindMoney report", report.Title);
        Row("Period", report.RangeLabel);
        Row("Comparison", report.ComparisonLabel);
        Row();
        Row("Metric", "Value");
        Row("Income", Number(report.Income));
        Row("Expenses", Number(report.Expense));
        Row("Net", Number(report.Net));
        Row("Savings rate", PercentNumber(report.SavingsRate));
        Row("Previous income", Number(report.PreviousIncome));
        Row("Previous expenses", Number(report.PreviousExpense));
        Row("Transactions", report.TransactionCount.ToString(Invariant));
        Row();
        Row("Category", "This period", "Previous period", "Change", "Share");
        foreach (var category in report.Categories)
        {
            Row(
                category.Name,
                Number(category.Amount),
                Number(category.PreviousAmount),
                category.ChangeText,
                PercentNumber(category.Share));
        }

        Row();
        Row("Health component", "Score", "Maximum", "Explanation");
        foreach (var component in report.Health.Components)
        {
            Row(component.Label, component.Score.ToString(Invariant), component.Max.ToString(Invariant), component.Explanation);
        }

        Row("Health score", report.Health.Score.ToString(Invariant));
        Row("Health label", report.Health.Label);
        Row();
        Row("Forecast", "Value");
        Row("Expected income", Number(report.Forecast.ExpectedIncome));
        Row("Expected expenses", Number(report.Forecast.ExpectedExpense));
        Row("Expected net", Number(report.Forecast.ExpectedNet));
        Row("Projected balance", Number(report.Forecast.ProjectedBalance));
        Row("Potential shortfall", Number(report.Forecast.PotentialShortfall));
        Row("Forecast confidence", report.Forecast.Confidence.ToString());
        Row("Forecast note", report.Forecast.Note);
        Row();
        Row("Savings goal", "Target", "Saved", "Progress");
        foreach (var goal in report.Goals)
        {
            var progress = goal.TargetAmount <= 0 ? 0 : (double)(goal.SavedAmount / goal.TargetAmount);
            Row(goal.Name, Number(goal.TargetAmount), Number(goal.SavedAmount), PercentNumber(progress));
        }

        Row();
        Row("Contribution date", "Goal", "Amount", "Note");
        var names = report.Goals.ToDictionary(goal => goal.Id, goal => goal.Name);
        foreach (var contribution in report.Contributions)
        {
            Row(
                contribution.Date.ToString("yyyy-MM-dd", Invariant),
                names.GetValueOrDefault(contribution.GoalId, "Goal"),
                Number(contribution.Amount),
                contribution.Note);
        }

        Row();
        Row("Insight", "Message", "Kind");
        foreach (var insight in report.Insights)
        {
            Row(insight.Title, insight.Message, insight.Kind.ToString());
        }

        return builder.ToString();
    }

    public static string ToHtml(FinancialReport report)
    {
        static string E(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);

        var builder = new StringBuilder();
        builder.AppendLine("<!DOCTYPE html>");
        builder.AppendLine("<html lang=\"en\"><head><meta charset=\"utf-8\">");
        builder.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
        builder.AppendLine($"<title>{E(report.Title)} · MindMoney</title>");
        builder.AppendLine("""
            <style>
              :root { --ink:#17211D; --muted:#66736D; --line:#E4E9E5; --surface:#FFFFFF; --bg:#F7F8F5; --accent:#059669; --soft:#E7F5EF; --warn:#B45309; --danger:#BE123C; }
              * { box-sizing:border-box; }
              body { margin:0; background:var(--bg); color:var(--ink); font-family:Segoe UI, Arial, sans-serif; }
              .page { max-width:1040px; margin:0 auto; padding:48px 32px 64px; }
              .brand { display:flex; align-items:center; gap:12px; margin-bottom:36px; }
              .mark { width:40px; height:40px; border-radius:14px; background:linear-gradient(135deg,#047857,#34D399); box-shadow:0 10px 22px rgba(5,150,105,.24); }
              .brand-name { font-weight:700; font-size:20px; letter-spacing:-.02em; }
              .brand-sub { color:var(--muted); font-size:12px; }
              h1 { font-size:34px; letter-spacing:-.03em; margin:0 0 6px; }
              .muted { color:var(--muted); }
              .meta { display:flex; gap:16px; flex-wrap:wrap; margin:10px 0 30px; font-size:13px; }
              .pill { background:var(--soft); color:#047857; border-radius:999px; padding:6px 12px; font-weight:600; }
              .grid { display:grid; grid-template-columns:repeat(4,1fr); gap:14px; margin-bottom:24px; }
              .card { background:var(--surface); border:1px solid var(--line); border-radius:20px; padding:20px; box-shadow:0 1px 2px rgba(23,33,29,.04); }
              .metric-label { color:var(--muted); font-size:12px; text-transform:uppercase; letter-spacing:.08em; }
              .metric-value { font-size:22px; font-weight:700; margin-top:8px; letter-spacing:-.02em; }
              .metric-sub { color:var(--muted); font-size:12px; margin-top:6px; }
              h2 { font-size:18px; letter-spacing:-.02em; margin:28px 0 12px; }
              .two { display:grid; grid-template-columns:1.25fr .75fr; gap:18px; }
              .chart { display:flex; align-items:flex-end; gap:16px; height:210px; padding:16px 8px 0; }
              .month { flex:1; display:flex; align-items:flex-end; justify-content:center; gap:4px; height:100%; }
              .bar { width:14px; border-radius:6px 6px 2px 2px; min-height:3px; }
              .bar-income { background:linear-gradient(180deg,#34D399,#059669); }
              .bar-expense { background:linear-gradient(180deg,#FDA4AF,#F43F5E); }
              .chart-labels { display:flex; gap:16px; margin-top:8px; }
              .chart-labels span { flex:1; text-align:center; color:var(--muted); font-size:11px; }
              .legend { display:flex; gap:16px; font-size:12px; color:var(--muted); margin-bottom:8px; }
              .dot { width:8px; height:8px; border-radius:50%; display:inline-block; margin-right:6px; }
              table { width:100%; border-collapse:collapse; }
              th { text-align:left; font-size:11px; color:var(--muted); text-transform:uppercase; letter-spacing:.06em; padding:10px 8px; border-bottom:1px solid var(--line); }
              td { padding:12px 8px; border-bottom:1px solid #F0F3F0; font-size:13px; }
              td.num, th.num { text-align:right; }
              .up { color:var(--danger); font-weight:600; }
              .down { color:var(--accent); font-weight:600; }
              .health { display:grid; gap:12px; }
              .health-row { display:grid; grid-template-columns:150px 1fr 54px; align-items:center; gap:12px; font-size:12px; }
              .track { height:8px; border-radius:99px; background:#EDF2EE; overflow:hidden; }
              .fill { height:100%; border-radius:99px; background:linear-gradient(90deg,#059669,#34D399); }
              .insight { border-left:3px solid var(--accent); padding:6px 0 6px 14px; margin:14px 0; }
              .insight h3 { font-size:14px; margin:0 0 4px; }
              .insight p { margin:0; color:var(--muted); font-size:13px; line-height:1.55; }
              .footer { margin-top:36px; padding-top:18px; border-top:1px solid var(--line); color:var(--muted); font-size:11px; display:flex; justify-content:space-between; gap:16px; }
              @media print { body { background:#fff; } .page { padding:20px; max-width:none; } .card { box-shadow:none; } }
              @media (max-width:760px) { .grid { grid-template-columns:repeat(2,1fr); } .two { grid-template-columns:1fr; } }
            </style>
            """);
        builder.AppendLine("</head><body><main class=\"page\">");
        builder.AppendLine("<div class=\"brand\"><div class=\"mark\"></div><div><div class=\"brand-name\">MindMoney</div><div class=\"brand-sub\">Local-first personal finance</div></div></div>");
        builder.AppendLine($"<h1>{E(report.Title)}</h1>");
        builder.AppendLine($"<div class=\"meta\"><span class=\"pill\">{E(report.RangeLabel)}</span><span class=\"muted\">{E(report.ComparisonLabel)}</span><span class=\"muted\">{E(report.TransactionCountText)}</span><span class=\"muted\">Generated {DateTime.Now:yyyy-MM-dd HH:mm}</span></div>");

        builder.AppendLine("<div class=\"grid\">");
        AppendMetric(builder, "Income", MoneyFormat.Dh(report.Income, false), $"Previous {MoneyFormat.Dh(report.PreviousIncome, false)}");
        AppendMetric(builder, "Expenses", MoneyFormat.Dh(report.Expense, false), $"Previous {MoneyFormat.Dh(report.PreviousExpense, false)}");
        AppendMetric(builder, "Net", MoneyFormat.SignedDh(report.Net), "Income minus expenses");
        AppendMetric(builder, "Savings rate", report.SavingsRateText, $"{report.MonthsWithData} active month(s)");
        builder.AppendLine("</div>");

        builder.AppendLine("<div class=\"two\"><section class=\"card\"><h2 style=\"margin-top:0\">Cash flow</h2>");
        builder.AppendLine("<div class=\"legend\"><span><i class=\"dot\" style=\"background:#059669\"></i>Income</span><span><i class=\"dot\" style=\"background:#F43F5E\"></i>Expenses</span></div>");
        builder.AppendLine("<div class=\"chart\">");
        var max = report.Trend.Count == 0 ? 0m : report.Trend.Max(p => Math.Max(p.Income, p.Expense));
        foreach (var point in report.Trend)
        {
            var incomeHeight = Height(point.Income, max);
            var expenseHeight = Height(point.Expense, max);
            builder.AppendLine($"<div class=\"month\"><div class=\"bar bar-income\" style=\"height:{incomeHeight}%\" title=\"Income {E(MoneyFormat.Dh(point.Income))}\"></div><div class=\"bar bar-expense\" style=\"height:{expenseHeight}%\" title=\"Expenses {E(MoneyFormat.Dh(point.Expense))}\"></div></div>");
        }

        builder.AppendLine("</div><div class=\"chart-labels\">");
        foreach (var point in report.Trend)
        {
            builder.AppendLine($"<span>{E(MoneyFormat.MonthShort(point.Month))}</span>");
        }

        builder.AppendLine("</div></section>");

        builder.AppendLine("<section class=\"card\"><h2 style=\"margin-top:0\">Health</h2>");
        builder.AppendLine($"<div style=\"font-size:36px;font-weight:700;letter-spacing:-.03em\">{report.Health.Score}<span style=\"font-size:14px;color:var(--muted)\">/100</span></div>");
        builder.AppendLine($"<div class=\"muted\" style=\"margin-bottom:16px\">{E(report.Health.Label)} · {E(report.Health.Summary)}</div><div class=\"health\">");
        foreach (var component in report.Health.Components)
        {
            builder.AppendLine($"<div class=\"health-row\"><span>{E(component.Label)}</span><div class=\"track\"><div class=\"fill\" style=\"width:{component.Percent:0.#}%\"></div></div><span style=\"text-align:right\">{component.Score}/{component.Max}</span></div>");
        }

        builder.AppendLine("</div></section></div>");

        builder.AppendLine("<h2>Categories</h2><div class=\"card\" style=\"padding:6px 16px\"><table><thead><tr><th>Category</th><th class=\"num\">This period</th><th class=\"num\">Previous</th><th class=\"num\">Change</th><th class=\"num\">Share</th></tr></thead><tbody>");
        foreach (var category in report.Categories)
        {
            var changeClass = category.IsNew ? string.Empty : category.IsUp ? "up" : "down";
            builder.AppendLine($"<tr><td>{E(category.Icon)} {E(category.Name)}</td><td class=\"num\">{E(category.AmountText)}</td><td class=\"num\">{E(MoneyFormat.Dh(category.PreviousAmount, false))}</td><td class=\"num {changeClass}\">{E(category.ChangeText)}</td><td class=\"num\">{E(category.ShareText)}</td></tr>");
        }

        builder.AppendLine("</tbody></table></div>");

        builder.AppendLine("<h2>Forecast</h2><div class=\"card\">");
        builder.AppendLine($"<div class=\"grid\" style=\"margin:0\"><div><div class=\"metric-label\">Expected income</div><div class=\"metric-value\">{E(MoneyFormat.Dh(report.Forecast.ExpectedIncome, false))}</div></div><div><div class=\"metric-label\">Expected expenses</div><div class=\"metric-value\">{E(MoneyFormat.Dh(report.Forecast.ExpectedExpense, false))}</div></div><div><div class=\"metric-label\">Projected balance</div><div class=\"metric-value\">{E(MoneyFormat.Dh(report.Forecast.ProjectedBalance, false))}</div></div><div><div class=\"metric-label\">Confidence</div><div class=\"metric-value\">{report.Forecast.Confidence}</div></div></div>");
        builder.AppendLine($"<p class=\"muted\" style=\"margin:14px 0 0;font-size:13px\">{E(report.Forecast.Note)}</p></div>");

        builder.AppendLine("<h2>Insights</h2><div class=\"card\">");
        foreach (var insight in report.Insights)
        {
            builder.AppendLine($"<div class=\"insight\"><h3>{E(insight.Title)}</h3><p>{E(insight.Message)}</p></div>");
        }

        builder.AppendLine("</div>");

        if (report.Goals.Count > 0)
        {
            builder.AppendLine("<h2>Savings goals</h2><div class=\"card\" style=\"padding:6px 16px\"><table><thead><tr><th>Goal</th><th class=\"num\">Target</th><th class=\"num\">Saved</th><th class=\"num\">Progress</th></tr></thead><tbody>");
            foreach (var goal in report.Goals)
            {
                var progress = goal.TargetAmount <= 0 ? 0 : (double)(goal.SavedAmount / goal.TargetAmount);
                builder.AppendLine($"<tr><td>{E(goal.Icon)} {E(goal.Name)}</td><td class=\"num\">{E(MoneyFormat.Dh(goal.TargetAmount, false))}</td><td class=\"num\">{E(MoneyFormat.Dh(goal.SavedAmount, false))}</td><td class=\"num\">{E(MoneyFormat.Percent(progress))}</td></tr>");
            }

            builder.AppendLine("</tbody></table></div>");
        }

        builder.AppendLine("<div class=\"footer\"><span>Generated locally by MindMoney. No data left this device.</span><span>Forecasts are estimates, not guarantees.</span></div>");
        builder.AppendLine("</main></body></html>");
        return builder.ToString();
    }

    public static string TransactionsCsv(IEnumerable<Transaction> transactions)
    {
        var builder = new StringBuilder();
        void Row(params string?[] cells)
            => builder.AppendLine(string.Join(",", cells.Select(Cell)));

        Row("Date", "Type", "Category", "Account", "Note", "Amount", "Signed amount");
        foreach (var transaction in transactions.OrderByDescending(t => t.Date).ThenByDescending(t => t.Id))
        {
            Row(
                transaction.Date.ToString("yyyy-MM-dd", Invariant),
                transaction.Type.ToString(),
                transaction.Category?.Name ?? "Uncategorized",
                transaction.Account?.Name ?? "Account",
                transaction.Note,
                Number(transaction.Amount),
                Number(transaction.SignedAmount));
        }

        return builder.ToString();
    }

    private static void AppendMetric(StringBuilder builder, string label, string value, string caption)
    {
        static string E(string value) => WebUtility.HtmlEncode(value);
        builder.AppendLine($"<div class=\"card\"><div class=\"metric-label\">{E(label)}</div><div class=\"metric-value\">{E(value)}</div><div class=\"metric-sub\">{E(caption)}</div></div>");
    }

    private static int Height(decimal value, decimal max)
    {
        if (max <= 0 || value <= 0)
        {
            return 2;
        }

        return Math.Max(2, (int)Math.Round((double)(value / max) * 100));
    }

    private static string Cell(string? value)
        => "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";

    private static string Number(decimal value) => value.ToString("0.00", Invariant);

    private static string PercentNumber(double ratio) => (ratio * 100).ToString("0.##", Invariant) + "%";
}
