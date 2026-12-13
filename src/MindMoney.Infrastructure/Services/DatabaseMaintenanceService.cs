using Microsoft.EntityFrameworkCore;
using MindMoney.Core.Contracts;
using MindMoney.Infrastructure.Data;

namespace MindMoney.Infrastructure.Services;

/// <summary>
/// Backup before destructive operations and reset only the signed-in user's finance data.
/// The user account itself is never removed by a data reset.
/// </summary>
public sealed class DatabaseMaintenanceService(
    IDbContextFactory<FinanceDbContext> contextFactory,
    IUserSession session,
    DatabaseOptions options) : IMaintenanceService
{
    public async Task<string> CreateBackupAsync(CancellationToken ct = default)
    {
        session.RequireUserId();
        return await DatabaseMigrator.CreateBackupAsync(options.DatabasePath, "manual", ct);
    }

    public async Task<string> ResetUserDataAsync(bool includeDemoData, CancellationToken ct = default)
    {
        var userId = session.RequireUserId();
        var backupPath = await CreateBackupAsync(ct);

        await using var db = await contextFactory.CreateDbContextAsync(ct);
        await DbInitializer.ResetUserDataAsync(db, userId, includeDemoData, ct);

        return backupPath;
    }
}
