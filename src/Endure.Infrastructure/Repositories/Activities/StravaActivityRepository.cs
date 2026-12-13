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
