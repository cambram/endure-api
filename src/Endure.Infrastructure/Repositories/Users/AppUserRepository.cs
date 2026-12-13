using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Strava;
using Endure.Domain.Modules.Users.Entities;
using Endure.Domain.Modules.Users.Repositories;
using Endure.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Endure.Infrastructure.Repositories.Users;

internal sealed class AppUserRepository : IAppUserRepository
{
    private const string StravaAthleteIndexName = "IX_AppUsers_StravaAthleteId";

    private readonly ApplicationDbContext _context;

    public AppUserRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<AppUser?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _context.AppUsers.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public Task<AppUser?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        return _context.AppUsers.FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
    }

    public Task<AppUser?> GetByStravaAthleteIdAsync(long stravaAthleteId, CancellationToken cancellationToken)
    {
        return _context.AppUsers.FirstOrDefaultAsync(u => u.StravaAthleteId == stravaAthleteId, cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetStravaSyncCandidateIdsAsync(DateOnly earliestCampaignEndDate, CancellationToken cancellationToken)
    {
        return await _context.AppUsers
            .Where(u => u.StravaAthleteId != null)
            .Where(u => _context.Campaigns.Any(c => c.AppUserId == u.Id && c.EndDate >= earliestCampaignEndDate))
            .OrderBy(u => u.Id)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(AppUser appUser, CancellationToken cancellationToken)
    {
        await _context.AppUsers.AddAsync(appUser, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: StravaAthleteIndexName })
        {
            throw new ConflictException(StravaMessages.AthleteAlreadyLinked);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("An account with this email already exists.");
        }
    }
}
