using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Campaigns.Repositories;
using Endure.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Endure.Infrastructure.Repositories.Campaigns;

internal sealed class CampaignRepository : ICampaignRepository
{
    private readonly ApplicationDbContext _context;

    public CampaignRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<Campaign?> GetByIdAsync(long id, Guid appUserId, CancellationToken cancellationToken)
    {
        return _context.Campaigns.FirstOrDefaultAsync(c => c.Id == id && c.AppUserId == appUserId, cancellationToken);
    }

    public Task<Campaign?> GetActiveAsync(Guid appUserId, DateOnly today, CancellationToken cancellationToken)
    {
        return _context.Campaigns
            .Where(c => c.AppUserId == appUserId && c.EndDate >= today)
            .OrderBy(c => c.StartDate)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<Campaign?> GetLatestEndedAsync(Guid appUserId, DateOnly today, CancellationToken cancellationToken)
    {
        return _context.Campaigns
            .Where(c => c.AppUserId == appUserId && c.EndDate < today)
            .OrderByDescending(c => c.EndDate)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Campaign>> ListAsync(Guid appUserId, CancellationToken cancellationToken)
    {
        return await _context.Campaigns
            .Where(c => c.AppUserId == appUserId)
            .OrderByDescending(c => c.StartDate)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> HasOverlapAsync(Guid appUserId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
    {
        return _context.Campaigns.AnyAsync(
            c => c.AppUserId == appUserId && c.StartDate <= endDate && c.EndDate >= startDate,
            cancellationToken);
    }

    public async Task AddAsync(Campaign campaign, CancellationToken cancellationToken)
    {
        await _context.Campaigns.AddAsync(campaign, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }
}
