namespace MindMoney.Core.Contracts;

/// <summary>Database backup and per-user data reset operations.</summary>
public interface IMaintenanceService
{
    Task<string> CreateBackupAsync(CancellationToken ct = default);

    Task<string> ResetUserDataAsync(bool includeDemoData, CancellationToken ct = default);
}
