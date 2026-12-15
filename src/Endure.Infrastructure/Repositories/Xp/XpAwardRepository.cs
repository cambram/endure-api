using Endure.Domain.Modules.Xp.Entities;
using Endure.Domain.Modules.Xp.Repositories;
using Endure.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Endure.Infrastructure.Repositories.Xp;

internal sealed class XpAwardRepository : IXpAwardRepository
{
    private readonly ApplicationDbContext _context;

    public XpAwardRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<XpAward>> ListByCampaignAsync(long campaignId, CancellationToken cancellationToken)
    {
        return await _context.XpAwards
            .AsNoTracking()
            .Where(a => a.CampaignId == campaignId)
            .OrderBy(a => a.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> InsertAsync(IReadOnlyCollection<XpAward> awards, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var inserted = 0;

        foreach (var award in awards)
        {
            var stat = award.Stat.ToString();
            var source = award.Source.ToString();

            inserted += await _context.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO "XpAwards" ("CampaignId", "ActivityId", "Stat", "Source", "AwardDate", "Xp", "PaceXp", "HeartRateXp", "CreatedAtUtc", "UpdatedAtUtc")
                VALUES ({award.CampaignId}, {award.ActivityId}, {stat}, {source}, {award.AwardDate}, {award.Xp}, {award.PaceXp}, {award.HeartRateXp}, {now}, {now})
                ON CONFLICT DO NOTHING
                """,
                cancellationToken);
        }

        return inserted;
    }
}
