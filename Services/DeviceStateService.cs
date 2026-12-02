using FireGuardIoT.Models;

namespace FireGuardIoT.Services;

public sealed class DeviceStateService
{
    private readonly object _gate = new();
    private DeviceStateRecord? _latest;

    public DeviceStateRecord? GetTechnicalState()
    {
        lock (_gate) return _latest is null ? null : Clone(_latest);
    }

    public PublicDeviceState GetPublicState()
    {
        lock (_gate)
        {
            var state = _latest;
            if (state is null)
                return new("fireguard-uno-01", null, false, null, null, 0, 0, false, false, false, false, false, false, false, false, "Automatic", long.MaxValue);

            var age = Math.Max(0, (long)(DateTime.UtcNow - state.ReceivedAtUtc).TotalSeconds);
            return new(state.DeviceId, state.ReceivedAtUtc, age <= 10,
                state.EffectiveTemperatureC, state.HumidityPercent, state.EffectiveSmokeAdc,
                state.WaterPercent, state.TemperatureSimulated, state.SmokeSimulated,
                state.DhtValid, state.SmokeReady, state.Emergency, state.PumpOn,
                state.AlarmOn, state.WaterLow, state.PumpMode, age);
        }
    }

    public (DeviceStateRecord State, bool EmergencyChanged) Update(TelemetryMessage telemetry)
    {
        lock (_gate)
        {
            var changed = _latest is null ? telemetry.Emergency : _latest.Emergency != telemetry.Emergency;
            _latest = new DeviceStateRecord
            {
                DeviceId = telemetry.DeviceId,
                BootId = telemetry.BootId,
                Sequence = telemetry.Sequence,
                ReceivedAtUtc = DateTime.UtcNow,
                RawTemperatureC = telemetry.RawTemperatureC,
                EffectiveTemperatureC = telemetry.EffectiveTemperatureC,
                HumidityPercent = telemetry.HumidityPercent,
                RawSmokeAdc = telemetry.RawSmokeAdc,
                EffectiveSmokeAdc = telemetry.EffectiveSmokeAdc,
                RawWaterAdc = telemetry.RawWaterAdc,
                WaterPercent = Math.Clamp(telemetry.WaterPercent, 0, 100),
                TemperatureSimulated = telemetry.TemperatureSimulated,
                SmokeSimulated = telemetry.SmokeSimulated,
                DhtValid = telemetry.DhtValid,
                SmokeReady = telemetry.SmokeReady,
                Emergency = telemetry.Emergency,
                PumpOn = telemetry.PumpOn,
                AlarmOn = telemetry.AlarmOn,
                WaterLow = telemetry.WaterLow,
                RssiDbm = telemetry.RssiDbm,
                UptimeMs = telemetry.UptimeMs,
                FirmwareVersion = telemetry.FirmwareVersion,
                PumpMode = telemetry.PumpMode,
                LastCommandId = telemetry.LastCommandId
            };
            return (Clone(_latest), changed);
        }
    }

    private static DeviceStateRecord Clone(DeviceStateRecord x) => new()
    {
        Id = x.Id, DeviceId = x.DeviceId, BootId = x.BootId, Sequence = x.Sequence,
        ReceivedAtUtc = x.ReceivedAtUtc, RawTemperatureC = x.RawTemperatureC,
        EffectiveTemperatureC = x.EffectiveTemperatureC, HumidityPercent = x.HumidityPercent,
        RawSmokeAdc = x.RawSmokeAdc, EffectiveSmokeAdc = x.EffectiveSmokeAdc,
        RawWaterAdc = x.RawWaterAdc, WaterPercent = x.WaterPercent,
        TemperatureSimulated = x.TemperatureSimulated, SmokeSimulated = x.SmokeSimulated,
        DhtValid = x.DhtValid, SmokeReady = x.SmokeReady, Emergency = x.Emergency,
        PumpOn = x.PumpOn, AlarmOn = x.AlarmOn, WaterLow = x.WaterLow,
        RssiDbm = x.RssiDbm, UptimeMs = x.UptimeMs, FirmwareVersion = x.FirmwareVersion,
        PumpMode = x.PumpMode, LastCommandId = x.LastCommandId
    };
}
