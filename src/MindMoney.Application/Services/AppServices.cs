using MindMoney.Application.Reporting;
using MindMoney.Core.Models;

namespace MindMoney.Application.Services;

public enum AppTheme
{
    Light = 0,
    Dark = 1
}

/// <summary>Swaps the active resource dictionary. Implemented by the desktop layer.</summary>
public interface IThemeService
{
    AppTheme Current { get; }
    event EventHandler? ThemeChanged;
    void Apply(AppTheme theme);
    void Toggle();
}

/// <summary>Non-sensitive local preferences (currently the visual theme).</summary>
public interface ISettingsService
{
    AppTheme Theme { get; }
    void SaveTheme(AppTheme theme);
}

public enum ToastKind
{
    Success = 0,
    Info = 1,
    Warning = 2,
    Error = 3
}

public sealed record ToastMessage(string Title, string Message, ToastKind Kind);

/// <summary>Transient feedback shown as an overlay in the main window.</summary>
public interface IToastService
{
    event EventHandler<ToastMessage>? Shown;
    void Show(string title, string message, ToastKind kind = ToastKind.Success);
}

/// <summary>Asks for a destination and writes export files. Implemented by the desktop layer.</summary>
public interface IExportService
{
    Task<string?> ExportReportAsync(FinancialReport report, ReportFormat format, CancellationToken ct = default);

    Task<string?> ExportTransactionsAsync(
        IReadOnlyList<Transaction> transactions,
        CancellationToken ct = default);
}
