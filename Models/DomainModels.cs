using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace FireGuardIoT.Models;

public sealed class ApplicationUser : IdentityUser
{
    [MaxLength(80)] public string DisplayName { get; set; } = "Administrador";
}

public enum PumpMode { Automatic, ForcedOn, ForcedOff }

public sealed class DeviceStateRecord
{
    public long Id { get; set; }
    [MaxLength(64)] public string DeviceId { get; set; } = "fireguard-uno-01";
    [MaxLength(64)] public string BootId { get; set; } = "";
    public ulong Sequence { get; set; }
    public DateTime ReceivedAtUtc { get; set; }
    public double? RawTemperatureC { get; set; }
    public double? EffectiveTemperatureC { get; set; }
    public double? HumidityPercent { get; set; }
    public int RawSmokeAdc { get; set; }
    public int EffectiveSmokeAdc { get; set; }
    public int RawWaterAdc { get; set; }
    public double WaterPercent { get; set; }
    public bool TemperatureSimulated { get; set; }
    public bool SmokeSimulated { get; set; }
    public bool DhtValid { get; set; }
    public bool SmokeReady { get; set; }
    public bool Emergency { get; set; }
    public bool PumpOn { get; set; }
    public bool AlarmOn { get; set; }
    public bool WaterLow { get; set; }
    public int RssiDbm { get; set; }
    public ulong UptimeMs { get; set; }
    [MaxLength(32)] public string FirmwareVersion { get; set; } = "unknown";
    [MaxLength(40)] public string PumpMode { get; set; } = Models.PumpMode.Automatic.ToString();
    [MaxLength(64)] public string? LastCommandId { get; set; }
}

public sealed class TelemetryBucket
{
    public long Id { get; set; }
    [MaxLength(64)] public string DeviceId { get; set; } = "";
    public DateTime BucketStartUtc { get; set; }
    public int SampleCount { get; set; }
    public double? TemperatureMin { get; set; }
    public double? TemperatureMax { get; set; }
    public double? TemperatureAverage { get; set; }
    public double? HumidityMin { get; set; }
    public double? HumidityMax { get; set; }
    public double? HumidityAverage { get; set; }
    public int SmokeMin { get; set; }
    public int SmokeMax { get; set; }
    public double SmokeAverage { get; set; }
    public double WaterMin { get; set; }
    public double WaterMax { get; set; }
    public double WaterAverage { get; set; }
    public bool Emergency { get; set; }
    public bool PumpOn { get; set; }
}

public sealed class FireGuardEvent
{
    public long Id { get; set; }
    [MaxLength(64)] public string DeviceId { get; set; } = "";
    public DateTime OccurredAtUtc { get; set; }
    [MaxLength(40)] public string Type { get; set; } = "Information";
    [MaxLength(20)] public string Severity { get; set; } = "Info";
    [MaxLength(500)] public string Message { get; set; } = "";
    public string? MetadataJson { get; set; }
}

public sealed class DeviceCommand
{
    public long Id { get; set; }
    [MaxLength(64)] public string CommandId { get; set; } = Guid.NewGuid().ToString("N");
    [MaxLength(64)] public string DeviceId { get; set; } = "";
    public DateTime IssuedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    [MaxLength(40)] public string Kind { get; set; } = "Control";
    public string PayloadJson { get; set; } = "{}";
    public DateTime? AcknowledgedAtUtc { get; set; }
    [MaxLength(30)] public string Status { get; set; } = "Pending";
}

public sealed class AuditLog
{
    public long Id { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    [MaxLength(160)] public string Actor { get; set; } = "system";
    [MaxLength(80)] public string Action { get; set; } = "";
    [MaxLength(64)] public string DeviceId { get; set; } = "";
    [MaxLength(500)] public string Detail { get; set; } = "";
    [MaxLength(64)] public string? CommandId { get; set; }
}

public sealed class ControlConfiguration
{
    public long Id { get; set; }
    [MaxLength(64)] public string DeviceId { get; set; } = "fireguard-uno-01";
    public PumpMode PumpMode { get; set; } = PumpMode.Automatic;
    public bool TemperatureSimulationEnabled { get; set; }
    [Range(0, 80)] public double SimulatedTemperatureC { get; set; } = 24;
    public bool SmokeSimulationEnabled { get; set; }
    [Range(0, 1023)] public int SimulatedSmokeAdc { get; set; }
    [Range(0, 80)] public double TemperatureThresholdC { get; set; } = 30;
    [Range(0, 1023)] public int SmokeThresholdAdc { get; set; } = 400;
    [Range(0, 1023)] public int WaterLowThresholdAdc { get; set; } = 100;
    [Range(0, 1023)] public int WaterEmptyAdc { get; set; } = 0;
    [Range(0, 1023)] public int WaterFullAdc { get; set; } = 700;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public IEnumerable<ValidationResult> Validate()
    {
        if (WaterFullAdc <= WaterEmptyAdc)
            yield return new ValidationResult("La calibración llena debe ser mayor que la vacía.", [nameof(WaterFullAdc)]);
        if (WaterLowThresholdAdc < WaterEmptyAdc || WaterLowThresholdAdc > WaterFullAdc)
            yield return new ValidationResult("El umbral de agua debe estar dentro de la calibración.", [nameof(WaterLowThresholdAdc)]);
    }
}
