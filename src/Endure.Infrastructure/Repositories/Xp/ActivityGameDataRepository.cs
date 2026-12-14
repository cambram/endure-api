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

    public async Task<IReadOnlyDictionary<long, int>> GetRollsAsync(IReadOnlyCollection<long> activityIds, CancellationToken cancellationToken)
    {
        return await _context.ActivityGameData
            .AsNoTracking()
            .Where(g => activityIds.Contains(g.ActivityId) && g.D20Roll != null)
            .ToDictionaryAsync(g => g.ActivityId, g => g.D20Roll!.Value, cancellationToken);
    }

    public async Task<int> SaveRollAsync(long activityId, int d20Roll, bool rolledWithAdvantage, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var storedRolls = await _context.Database.SqlQuery<int>(
            $"""
            INSERT INTO "ActivityGameData" ("ActivityId", "D20Roll", "RolledWithAdvantage", "CreatedAtUtc", "UpdatedAtUtc")
            VALUES ({activityId}, {d20Roll}, {rolledWithAdvantage}, {now}, {now})
            ON CONFLICT ("ActivityId") DO UPDATE SET
                "D20Roll" = COALESCE("ActivityGameData"."D20Roll", EXCLUDED."D20Roll"),
                "RolledWithAdvantage" = COALESCE("ActivityGameData"."RolledWithAdvantage", EXCLUDED."RolledWithAdvantage"),
                "UpdatedAtUtc" = EXCLUDED."UpdatedAtUtc"
            RETURNING "D20Roll" AS "Value"
            """)
            .ToListAsync(cancellationToken);

        return storedRolls[0];
    }
}
