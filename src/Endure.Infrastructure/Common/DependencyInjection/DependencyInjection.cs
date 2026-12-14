using Endure.Application.Common.Configuration;
using Endure.Application.Common.Contracts;
using Endure.Domain.Modules.Activities.Repositories;
using Endure.Domain.Modules.Campaigns.Repositories;
using Endure.Domain.Modules.Recovery.Repositories;
using Endure.Domain.Modules.Users.Repositories;
using Endure.Domain.Modules.Xp.Repositories;
using Endure.Infrastructure.Authentication;
using Endure.Infrastructure.Persistence;
using Endure.Infrastructure.Randomness;
using Endure.Infrastructure.Repositories.Activities;
using Endure.Infrastructure.Repositories.Campaigns;
using Endure.Infrastructure.Repositories.Recovery;
using Endure.Infrastructure.Repositories.Users;
using Endure.Infrastructure.Repositories.Xp;
using Endure.Infrastructure.Strava;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Endure.Infrastructure.Common.DependencyInjection;

public static class DependencyInjection
{
    public static IHostApplicationBuilder AddInfrastructureDependencies(this IHostApplicationBuilder builder)
    {
        AddDatabase(builder.Services, builder.Configuration);
        AddRepositories(builder.Services);
        AddAuthentication(builder.Services, builder.Configuration);
        AddStrava(builder.Services, builder.Configuration);
        AddDataProtection(builder.Services, builder.Configuration);
        AddRandomness(builder.Services);

        return builder;
    }

    private static void AddDatabase(IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

        services.AddNpgsql<ApplicationDbContext>(connectionString);
    }

    private static void AddRepositories(IServiceCollection services)
    {
        services.AddScoped<IAppUserRepository, AppUserRepository>();
        services.AddScoped<ICampaignRepository, CampaignRepository>();
        services.AddScoped<IStravaActivityRepository, StravaActivityRepository>();
        services.AddScoped<IXpConfigRepository, XpConfigRepository>();
        services.AddScoped<IXpAwardRepository, XpAwardRepository>();
        services.AddScoped<IActivityGameDataRepository, ActivityGameDataRepository>();
        services.AddScoped<IRecoveryLogRepository, RecoveryLogRepository>();
    }

    private static void AddAuthentication(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(HasUsableKey, JwtOptions.InvalidKeyMessage)
            .Validate(HasUsableLifetime, JwtOptions.InvalidLifetimeMessage)
            .ValidateOnStart();

        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();
    }

    private static bool HasUsableKey(JwtOptions options)
    {
        return options.HasUsableKey();
    }

    private static bool HasUsableLifetime(JwtOptions options)
    {
        return options.HasUsableLifetime();
    }

    private static void AddDataProtection(IServiceCollection services, IConfiguration configuration)
    {
        var keysPath = configuration["DataProtection:KeysPath"];

        if (string.IsNullOrWhiteSpace(keysPath))
        {
            keysPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Endure",
                "DataProtectionKeys");
        }

        services.AddDataProtection()
            .SetApplicationName("Endure")
            .PersistKeysToFileSystem(new DirectoryInfo(keysPath));
    }

    private static void AddRandomness(IServiceCollection services)
    {
        services.AddSingleton<IDiceRoller, DiceRoller>();
    }

    private static void AddStrava(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<StravaOptions>()
            .Bind(configuration.GetSection(StravaOptions.SectionName))
            .Validate(HasClientId, StravaOptions.InvalidClientIdMessage)
            .Validate(HasClientSecret, StravaOptions.InvalidClientSecretMessage)
            .Validate(HasUsableRedirectUri, StravaOptions.InvalidRedirectUriMessage)
            .ValidateOnStart();

        services.AddHttpClient<StravaClient>(ConfigureStravaHttpClient);
        services.AddScoped<IStravaOAuthClient, StravaOAuthClient>();
        services.AddScoped<IStravaActivityClient, StravaActivityClient>();
        services.AddScoped<IStravaTokenProvider, StravaTokenProvider>();
        services.AddSingleton<IStravaStateProtector, StravaStateProtector>();
    }

    private static void ConfigureStravaHttpClient(HttpClient httpClient)
    {
        httpClient.BaseAddress = new Uri(StravaOptions.BaseUrl);
    }

    private static bool HasClientId(StravaOptions options)
    {
        return options.HasClientId();
    }

    private static bool HasClientSecret(StravaOptions options)
    {
        return options.HasClientSecret();
    }

    private static bool HasUsableRedirectUri(StravaOptions options)
    {
        return options.HasUsableRedirectUri();
    }
}
