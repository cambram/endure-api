using Endure.Domain.Modules.Xp.Entities;
using Endure.Domain.Modules.Xp.Repositories;
using Endure.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Endure.Infrastructure.Repositories.Xp;

internal sealed class ActivityGameDataRepository : IActivityGameDataRepository
{
    private readonly ApplicationDbContext _context;

    public ActivityGameDataRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<int?> GetRollAsync(long activityId, CancellationToken cancellationToken)
    {
        return _context.ActivityGameData
            .AsNoTracking()
            .Where(g => g.ActivityId == activityId)
            .Select(g => g.D20Roll)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<long, ActivityGameData>> GetRollsAsync(IReadOnlyCollection<long> activityIds, CancellationToken cancellationToken)
    {
        return await _context.ActivityGameData
            .AsNoTracking()
            .Where(g => activityIds.Contains(g.ActivityId) && g.D20Roll != null)
            .ToDictionaryAsync(g => g.ActivityId, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<long, bool>> GetRecoveryOverridesAsync(IReadOnlyCollection<long> activityIds, CancellationToken cancellationToken)
    {
        return await _context.ActivityGameData
            .AsNoTracking()
            .Where(g => activityIds.Contains(g.ActivityId) && g.RecoveryOverride != null)
            .ToDictionaryAsync(g => g.ActivityId, g => g.RecoveryOverride!.Value, cancellationToken);
    }

    public async Task SetRecoveryOverrideAsync(long activityId, bool? recoveryOverride, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        await _context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "ActivityGameData" ("ActivityId", "RecoveryOverride", "CreatedAtUtc", "UpdatedAtUtc")
            VALUES ({activityId}, {recoveryOverride}, {now}, {now})
            ON CONFLICT ("ActivityId") DO UPDATE SET
                "RecoveryOverride" = EXCLUDED."RecoveryOverride",
                "UpdatedAtUtc" = EXCLUDED."UpdatedAtUtc"
            """,
            cancellationToken);
    }

    public async Task<int> SaveRollAsync(long activityId, int d20Roll, int? d20DroppedRoll, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var rolledWithAdvantage = d20DroppedRoll is not null;

        var storedRolls = await _context.Database.SqlQuery<int>(
            $"""
            INSERT INTO "ActivityGameData" ("ActivityId", "D20Roll", "D20DroppedRoll", "RolledWithAdvantage", "CreatedAtUtc", "UpdatedAtUtc")
            VALUES ({activityId}, {d20Roll}, {d20DroppedRoll}, {rolledWithAdvantage}, {now}, {now})
            ON CONFLICT ("ActivityId") DO UPDATE SET
                "D20Roll" = COALESCE("ActivityGameData"."D20Roll", EXCLUDED."D20Roll"),
                "D20DroppedRoll" = CASE WHEN "ActivityGameData"."D20Roll" IS NULL THEN EXCLUDED."D20DroppedRoll" ELSE "ActivityGameData"."D20DroppedRoll" END,
                "RolledWithAdvantage" = COALESCE("ActivityGameData"."RolledWithAdvantage", EXCLUDED."RolledWithAdvantage"),
                "UpdatedAtUtc" = EXCLUDED."UpdatedAtUtc"
            RETURNING "D20Roll" AS "Value"
            """)
            .ToListAsync(cancellationToken);

        return storedRolls[0];
    }
}
