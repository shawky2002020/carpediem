using Microsoft.EntityFrameworkCore;

namespace Carpediem.Infrastructure.Persistence;

/// <summary>Orders event authority, lifecycle and placement writes across all API replicas.</summary>
public static class EventOperationGate
{
    public static async Task AcquireAsync(CarpediemDbContext db, Guid eventId, CancellationToken cancellationToken)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("The event operation gate requires a transaction.");
        var resource = $"carpediem:event:{eventId:D}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource={resource}, @LockMode='Exclusive',
                @LockOwner='Transaction', @LockTimeout=15000;
            IF @result < 0 THROW 51000, 'Could not acquire the event operation gate.', 1;
            """, cancellationToken);
    }
}
