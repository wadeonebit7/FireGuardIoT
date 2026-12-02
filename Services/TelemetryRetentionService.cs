using FireGuardIoT.Data;
using Microsoft.EntityFrameworkCore;

namespace FireGuardIoT.Services;

public sealed class TelemetryRetentionService(IDbContextFactory<AppDbContext> factory, ILogger<TelemetryRetentionService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromHours(6), stoppingToken);
                await using var db = await factory.CreateDbContextAsync(stoppingToken);
                var cutoff = DateTime.UtcNow.AddDays(-30);
                var removed = await db.TelemetryBuckets.Where(x => x.BucketStartUtc < cutoff).ExecuteDeleteAsync(stoppingToken);
                logger.LogInformation("Retención de telemetría: {Count} intervalos eliminados", removed);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            catch (Exception ex) { logger.LogWarning(ex, "No se pudo ejecutar la retención de telemetría"); }
        }
    }
}
