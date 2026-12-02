using FireGuardIoT.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FireGuardIoT.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<DeviceStateRecord> DeviceStates => Set<DeviceStateRecord>();
    public DbSet<TelemetryBucket> TelemetryBuckets => Set<TelemetryBucket>();
    public DbSet<FireGuardEvent> Events => Set<FireGuardEvent>();
    public DbSet<DeviceCommand> DeviceCommands => Set<DeviceCommand>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ControlConfiguration> ControlConfigurations => Set<ControlConfiguration>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<DeviceStateRecord>().HasIndex(x => x.DeviceId).IsUnique();
        builder.Entity<TelemetryBucket>().HasIndex(x => new { x.DeviceId, x.BucketStartUtc }).IsUnique();
        builder.Entity<FireGuardEvent>().HasIndex(x => x.OccurredAtUtc);
        builder.Entity<DeviceCommand>().HasIndex(x => x.CommandId).IsUnique();
        builder.Entity<AuditLog>().HasIndex(x => x.OccurredAtUtc);
        builder.Entity<ControlConfiguration>().HasIndex(x => x.DeviceId).IsUnique();
    }
}
