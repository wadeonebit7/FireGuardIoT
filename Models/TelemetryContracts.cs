using System.Text.Json.Serialization;

namespace FireGuardIoT.Models;

public sealed record TelemetryMessage
{
    [JsonPropertyName("deviceId")] public string DeviceId { get; init; } = "";
    [JsonPropertyName("bootId")] public string BootId { get; init; } = "";
    [JsonPropertyName("sequence")] public ulong Sequence { get; init; }
    [JsonPropertyName("uptimeMs")] public ulong UptimeMs { get; init; }
    [JsonPropertyName("firmwareVersion")] public string FirmwareVersion { get; init; } = "unknown";
    [JsonPropertyName("rawTemperatureC")] public double? RawTemperatureC { get; init; }
    [JsonPropertyName("effectiveTemperatureC")] public double? EffectiveTemperatureC { get; init; }
    [JsonPropertyName("humidityPercent")] public double? HumidityPercent { get; init; }
    [JsonPropertyName("rawSmokeAdc")] public int RawSmokeAdc { get; init; }
    [JsonPropertyName("effectiveSmokeAdc")] public int EffectiveSmokeAdc { get; init; }
    [JsonPropertyName("rawWaterAdc")] public int RawWaterAdc { get; init; }
    [JsonPropertyName("waterPercent")] public double WaterPercent { get; init; }
    [JsonPropertyName("temperatureSimulated")] public bool TemperatureSimulated { get; init; }
    [JsonPropertyName("smokeSimulated")] public bool SmokeSimulated { get; init; }
    [JsonPropertyName("dhtValid")] public bool DhtValid { get; init; }
    [JsonPropertyName("smokeReady")] public bool SmokeReady { get; init; }
    [JsonPropertyName("emergency")] public bool Emergency { get; init; }
    [JsonPropertyName("pumpOn")] public bool PumpOn { get; init; }
    [JsonPropertyName("alarmOn")] public bool AlarmOn { get; init; }
    [JsonPropertyName("waterLow")] public bool WaterLow { get; init; }
    [JsonPropertyName("rssiDbm")] public int RssiDbm { get; init; }
    [JsonPropertyName("pumpMode")] public string PumpMode { get; init; } = "Automatic";
    [JsonPropertyName("lastCommandId")] public string? LastCommandId { get; init; }
}

public sealed record CommandAcknowledgement
{
    [JsonPropertyName("deviceId")] public string DeviceId { get; init; } = "";
    [JsonPropertyName("commandId")] public string CommandId { get; init; } = "";
    [JsonPropertyName("status")] public string Status { get; init; } = "Applied";
    [JsonPropertyName("message")] public string? Message { get; init; }
}

public sealed record DeviceCommandEnvelope(
    string CommandId,
    long ExpiresInMs,
    string PumpMode,
    bool TemperatureSimulationEnabled,
    double SimulatedTemperatureC,
    bool SmokeSimulationEnabled,
    int SimulatedSmokeAdc,
    double TemperatureThresholdC,
    int SmokeThresholdAdc,
    int WaterLowThresholdAdc,
    int WaterEmptyAdc,
    int WaterFullAdc);

public sealed record PublicDeviceState(
    string DeviceId,
    DateTime? ReceivedAtUtc,
    bool Connected,
    double? TemperatureC,
    double? HumidityPercent,
    int SmokeAdc,
    double WaterPercent,
    bool TemperatureSimulated,
    bool SmokeSimulated,
    bool DhtValid,
    bool SmokeReady,
    bool Emergency,
    bool PumpOn,
    bool AlarmOn,
    bool WaterLow,
    string PumpMode,
    long AgeSeconds);
