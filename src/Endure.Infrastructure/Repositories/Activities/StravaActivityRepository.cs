using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Activities.Repositories;
using Endure.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Endure.Infrastructure.Repositories.Activities;

internal sealed class StravaActivityRepository : IStravaActivityRepository
{
    private readonly ApplicationDbContext _context;

    public StravaActivityRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<StravaActivity>> ListInWindowAsync(Guid appUserId, DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken)
    {
        return await _context.StravaActivities
            .Where(a => a.AppUserId == appUserId && a.StartDate >= fromUtc && a.StartDate < toUtc)
            .OrderByDescending(a => a.StartDate)
            .ToListAsync(cancellationToken);
    }

    public Task<StravaActivity?> GetByIdAsync(long id, Guid appUserId, CancellationToken cancellationToken)
    {
        return _context.StravaActivities
            .AsNoTracking()
            .SingleOrDefaultAsync(a => a.Id == id && a.AppUserId == appUserId, cancellationToken);
    }

    public async Task UpsertAsync(IReadOnlyCollection<StravaActivity> activities, CancellationToken cancellationToken)
    {
        var ids = activities.Select(a => a.Id).Distinct().ToList();

        var existingById = await _context.StravaActivities
            .Where(a => ids.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, cancellationToken);

        foreach (var activity in activities)
        {
            if (existingById.TryGetValue(activity.Id, out var existing))
            {
                activity.AppUserId = existing.AppUserId;
                activity.CreatedAtUtc = existing.CreatedAtUtc;
                _context.Entry(existing).CurrentValues.SetValues(activity);
            }
            else
            {
                existingById[activity.Id] = activity;
                _context.StravaActivities.Add(activity);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
