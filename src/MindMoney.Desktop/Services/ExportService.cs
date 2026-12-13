using System.IO;
using System.Text;
using Microsoft.Extensions.Logging;
using MindMoney.Application.Reporting;
using MindMoney.Application.Services;
using MindMoney.Core.Models;
using Microsoft.Win32;

namespace MindMoney.Desktop.Services;

public sealed class ExportService(AppEnvironment environment) : IExportService
{
    public async Task<string?> ExportReportAsync(
        FinancialReport report,
        ReportFormat format,
        CancellationToken ct = default)
    {
        var extension = format == ReportFormat.Csv ? ".csv" : ".html";
        var dialog = new SaveFileDialog
        {
            Title = "Export MindMoney report",
            Filter = format == ReportFormat.Csv
                ? "CSV spreadsheet (*.csv)|*.csv"
                : "HTML report (*.html)|*.html",
            DefaultExt = extension,
            AddExtension = true,
            FileName = $"mindmoney-{Slug(report.Title)}{extension}",
            InitialDirectory = environment.DataFolder
        };

        if (dialog.ShowDialog(System.Windows.Application.Current.MainWindow) != true)
        {
            return null;
        }

        var content = format == ReportFormat.Csv
            ? ReportExporter.ToCsv(report)
            : ReportExporter.ToHtml(report);

        await File.WriteAllTextAsync(dialog.FileName, content, new UTF8Encoding(true), ct);
        return dialog.FileName;
    }

    public async Task<string?> ExportTransactionsAsync(
        IReadOnlyList<Transaction> transactions,
        CancellationToken ct = default)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Export transactions",
            Filter = "CSV spreadsheet (*.csv)|*.csv",
            DefaultExt = ".csv",
            AddExtension = true,
            FileName = $"mindmoney-transactions-{DateTime.Now:yyyy-MM-dd}.csv",
            InitialDirectory = environment.DataFolder
        };

        if (dialog.ShowDialog(System.Windows.Application.Current.MainWindow) != true)
        {
            return null;
        }

        await File.WriteAllTextAsync(
            dialog.FileName,
            ReportExporter.TransactionsCsv(transactions),
            new UTF8Encoding(true),
            ct);
        return dialog.FileName;
    }

    private static string Slug(string value)
    {
        var builder = new StringBuilder();
        foreach (var ch in value.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(ch))
            {
                builder.Append(ch);
            }
            else if (builder.Length > 0 && builder[^1] != '-')
            {
                builder.Append('-');
            }
        }

        return builder.ToString().Trim('-');
    }
}

public sealed class FileLoggerProvider : ILoggerProvider
{
    private readonly string _folder;
    private readonly object _gate = new();

    public FileLoggerProvider(string folder)
    {
        _folder = folder;
        Directory.CreateDirectory(folder);
    }

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    public void Dispose()
    {
    }

    private void Write(string category, LogLevel level, string message, Exception? exception)
    {
        try
        {
            var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {category}: {message}";
            if (exception is not null)
            {
                line += Environment.NewLine + exception;
            }

            lock (_gate)
            {
                File.AppendAllText(
                    Path.Combine(_folder, $"mindmoney-{DateTime.Now:yyyyMMdd}.log"),
                    line + Environment.NewLine);
            }
        }
        catch
        {
            // Logging must never break a workflow.
        }
    }

    private sealed class FileLogger(FileLoggerProvider provider, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            provider.Write(category, logLevel, formatter(state, exception), exception);
        }
    }
}
