using Endure.Domain.Common.Entities;
using Endure.Domain.Modules.Activities.Entities;
using Endure.Domain.Modules.Campaigns.Entities;
using Endure.Domain.Modules.Recovery.Entities;
using Endure.Domain.Modules.Users.Entities;
using Endure.Domain.Modules.Xp.Entities;
using Endure.Infrastructure.Persistence.Configuration.Users;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace Endure.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext
{
    private readonly IDataProtectionProvider _dataProtectionProvider;

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, IDataProtectionProvider dataProtectionProvider)
        : base(options)
    {
        _dataProtectionProvider = dataProtectionProvider;
    }

    public DbSet<AppUser> AppUsers
    {
        get
        {
            return Set<AppUser>();
        }
    }

    public DbSet<Campaign> Campaigns
    {
        get
        {
            return Set<Campaign>();
        }
    }

    public DbSet<StravaActivity> StravaActivities
    {
        get
        {
            return Set<StravaActivity>();
        }
    }

    public DbSet<XpConfig> XpConfigs
    {
        get
        {
            return Set<XpConfig>();
        }
    }

    public DbSet<XpAward> XpAwards
    {
        get
        {
            return Set<XpAward>();
        }
    }

    public DbSet<ActivityGameData> ActivityGameData
    {
        get
        {
            return Set<ActivityGameData>();
        }
    }

    public DbSet<RecoveryLog> RecoveryLogs
    {
        get
        {
            return Set<RecoveryLog>();
        }
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly, HasDefaultConstructor);
        builder.ApplyConfiguration(new AppUserConfiguration(_dataProtectionProvider));
    }

    private static bool HasDefaultConstructor(Type configurationType)
    {
        return configurationType.GetConstructor(Type.EmptyTypes) is not null;
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAtUtc = now;
                entry.Entity.UpdatedAtUtc = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAtUtc = now;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
