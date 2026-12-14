using Endure.Api.Common.Configuration;
using Endure.Application.Common.Exceptions;
using Endure.Application.Modules.Strava.Commands;
using Endure.Domain.Modules.Users.Repositories;
using MediatR;
using Microsoft.Extensions.Options;

namespace Endure.Api.Common.Services;

internal sealed class StravaSyncWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptions<StravaSyncOptions> _options;
    private readonly ILogger<StravaSyncWorker> _logger;

    public StravaSyncWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<StravaSyncOptions> options,
        ILogger<StravaSyncWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromMinutes(_options.Value.IntervalMinutes);
        using var timer = new PeriodicTimer(interval);

        _logger.LogInformation("Strava sync worker started. Interval: {Interval}.", interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RunTickAsync(stoppingToken);
        }
    }

    private async Task RunTickAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<Guid> appUserIds;

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var appUserRepository = scope.ServiceProvider.GetRequiredService<IAppUserRepository>();
            var earliestCampaignEndDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-3);
            appUserIds = await appUserRepository.GetStravaSyncCandidateIdsAsync(earliestCampaignEndDate, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Strava sync tick could not list users.");
            return;
        }

        var synced = 0;
        var skipped = 0;
        var failed = 0;
        var awardsInserted = 0;
        var rateLimited = false;

        foreach (var appUserId in appUserIds)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                var result = await sender.Send(new SyncUserActivitiesCommand(appUserId), cancellationToken);

                if (result.Skipped)
                {
                    skipped++;
                }
                else
                {
                    synced++;
                    awardsInserted += result.AwardsInserted;
                }
            }
            catch (StravaRateLimitException)
            {
                rateLimited = true;
                _logger.LogWarning("Strava returned 429. Stopping this tick, the next tick retries.");
                break;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                failed++;
                _logger.LogError(exception, "Strava sync failed for user {AppUserId}.", appUserId);
            }
        }

        _logger.LogInformation(
            "Strava sync tick done. Users: {Users}, synced: {Synced}, skipped: {Skipped}, failed: {Failed}, rate limited: {RateLimited}, XP awards inserted: {AwardsInserted}.",
            appUserIds.Count,
            synced,
            skipped,
            failed,
            rateLimited,
            awardsInserted);
    }
}
