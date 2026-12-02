using System.ComponentModel.DataAnnotations;

namespace FireGuardIoT.Models;

public sealed class LoginViewModel
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public sealed class AdminDashboardViewModel
{
    public required PublicDeviceState PublicState { get; init; }
    public DeviceStateRecord? TechnicalState { get; init; }
    public required ControlConfiguration Configuration { get; init; }
    public IReadOnlyList<FireGuardEvent> RecentEvents { get; init; } = [];
    public IReadOnlyList<AuditLog> RecentAudit { get; init; } = [];
}

public sealed class HistoryViewModel
{
    public IReadOnlyList<TelemetryBucket> Telemetry { get; init; } = [];
    public IReadOnlyList<FireGuardEvent> Events { get; init; } = [];
    public int Page { get; init; }
    public int TotalPages { get; init; }
    public string? Type { get; init; }
}

public sealed class ControlUpdateModel
{
    [Required] public PumpMode PumpMode { get; set; }
    public bool TemperatureSimulationEnabled { get; set; }
    [Range(0, 80)] public double SimulatedTemperatureC { get; set; }
    public bool SmokeSimulationEnabled { get; set; }
    [Range(0, 1023)] public int SimulatedSmokeAdc { get; set; }
    public bool ConfirmForcedOffDuringEmergency { get; set; }
}

public sealed class ThresholdUpdateModel
{
    [Range(0, 80)] public double TemperatureThresholdC { get; set; }
    [Range(0, 1023)] public int SmokeThresholdAdc { get; set; }
    [Range(0, 1023)] public int WaterLowThresholdAdc { get; set; }
    [Range(0, 1023)] public int WaterEmptyAdc { get; set; }
    [Range(0, 1023)] public int WaterFullAdc { get; set; }
}
