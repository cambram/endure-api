using System.Security.Claims;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Endure.Api.Common.Configuration;
using Endure.Api.Common.Exceptions;
using Endure.Api.Common.Schemas;
using Endure.Api.Common.Services;
using Endure.Application.Common.Configuration;
using Endure.Application.Common.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Endure.Api.Common.DependencyInjection;

internal static class DependencyInjection
{
    internal static IHostApplicationBuilder AddApiDependencies(this IHostApplicationBuilder builder)
    {
        AddAuthentication(builder.Services);
        AddCurrentUser(builder.Services);
        AddSwagger(builder.Services);
        AddExceptionHandling(builder.Services);
        AddRateLimiting(builder.Services);
        AddCors(builder.Services);
        AddJson(builder.Services);
        AddStravaSyncWorker(builder.Services);

        return builder;
    }

    private static void AddStravaSyncWorker(IServiceCollection services)
    {
        services.AddOptions<StravaSyncOptions>()
            .BindConfiguration(StravaSyncOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHostedService<StravaSyncWorker>();
    }

    private static void AddJson(IServiceCollection services)
    {
        services.ConfigureHttpJsonOptions(ConfigureJson);
    }

    private static void ConfigureJson(JsonOptions options)
    {
        options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
    }

    private static void AddCors(IServiceCollection services)
    {
        services.AddCors();

        services.AddOptions<CorsOptions>()
            .Configure<IConfiguration>(ConfigureCors);
    }

    private static void ConfigureCors(CorsOptions options, IConfiguration configuration)
    {
        var allowedOrigins = configuration.GetSection(CorsPolicies.AllowedOriginsKey).Get<string[]>() ?? [];

        var frontendPolicy = new CorsPolicyBuilder(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .Build();

        options.AddPolicy(CorsPolicies.Frontend, frontendPolicy);
    }

    private static void AddRateLimiting(IServiceCollection services)
    {
        services.AddRateLimiter(ConfigureRateLimiter);
    }

    private static void ConfigureRateLimiter(RateLimiterOptions options)
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy(RateLimitPolicies.Auth, GetAuthPartition);
        options.AddPolicy(RateLimitPolicies.Sync, GetSyncPartition);
    }

    private static RateLimitPartition<string> GetAuthPartition(HttpContext httpContext)
    {
        var clientIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(clientIp, CreateAuthLimiterOptions);
    }

    private static RateLimitPartition<string> GetSyncPartition(HttpContext httpContext)
    {
        var appUserId = httpContext.User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(appUserId, CreateSyncLimiterOptions);
    }

    private static FixedWindowRateLimiterOptions CreateSyncLimiterOptions(string appUserId)
    {
        return new FixedWindowRateLimiterOptions
        {
            PermitLimit = RateLimitPolicies.SyncPermitLimit,
            Window = RateLimitPolicies.SyncWindow,
            QueueLimit = 0
        };
    }

    private static FixedWindowRateLimiterOptions CreateAuthLimiterOptions(string clientIp)
    {
        return new FixedWindowRateLimiterOptions
        {
            PermitLimit = RateLimitPolicies.AuthPermitLimit,
            Window = RateLimitPolicies.AuthWindow,
            QueueLimit = 0
        };
    }

    private static void AddExceptionHandling(IServiceCollection services)
    {
        services.AddProblemDetails();
        services.AddExceptionHandler<ExceptionHandler>();
    }

    private static void AddAuthentication(IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>(ConfigureJwtBearer);

        services.AddAuthorization();
    }

    private static void ConfigureJwtBearer(JwtBearerOptions options, IOptions<JwtOptions> jwtOptions)
    {
        var jwt = jwtOptions.Value;

        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(jwt.GetSigningKeyBytes()),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    }

    private static void AddCurrentUser(IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
    }

    private static void AddSwagger(IServiceCollection services)
    {
        services.AddOpenApi(ConfigureOpenApi);
    }

    private static void ConfigureOpenApi(OpenApiOptions options)
    {
        options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
        options.AddOperationTransformer<AuthorizationRequirementOperationTransformer>();
    }
}
