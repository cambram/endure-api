using Endure.Domain.Modules.Xp.Entities;
using Endure.Domain.Modules.Xp.Repositories;
using Endure.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Endure.Infrastructure.Repositories.Xp;

internal sealed class XpConfigRepository : IXpConfigRepository
{
    private readonly ApplicationDbContext _context;

    public XpConfigRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<XpConfig> GetAsync(CancellationToken cancellationToken)
    {
        return _context.XpConfigs.AsNoTracking().SingleAsync(cancellationToken);
    }
}
