using Microsoft.EntityFrameworkCore;

namespace Entities;

/// <summary>
/// Transactions atomiques pour les opérations multi-entités dans les repositories (pattern API).
/// </summary>
public static class AppDbTransactionExtensions
{
    public static Task ExecuteInTransactionAsync(
        this AppDB db,
        Func<Task> action,
        CancellationToken cancellationToken = default) =>
        db.ExecuteInTransactionAsync(
            async () =>
            {
                await action();
                return true;
            },
            cancellationToken);

    public static async Task<T> ExecuteInTransactionAsync<T>(
        this AppDB db,
        Func<Task<T>> action,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var result = await action();
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
