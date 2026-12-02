using FireGuardIoT.Models;
using FireGuardIoT.Services;
using Xunit;

namespace FireGuardIoT.Tests;

public sealed class TelemetryTests
{
    [Fact]
    public void PublicState_ExposesEffectiveReadingsAndSimulationSource()
    {
        var service = new DeviceStateService();
        service.Update(Sample(sequence: 1, temperature: 41.5, smoke: 620) with
        {
            TemperatureSimulated = true,
            SmokeSimulated = true,
            Emergency = true,
            PumpOn = true
        });
        var state = service.GetPublicState();
        Assert.True(state.Connected);
        Assert.True(state.Emergency);
        Assert.True(state.TemperatureSimulated);
        Assert.Equal(41.5, state.TemperatureC);
        Assert.Equal(620, state.SmokeAdc);
    }

    [Fact]
    public void Accumulator_ProducesTenSecondMinMaxAndAverage()
    {
        var accumulator = new TelemetryAccumulator();
        var start = new DateTime(2026, 12, 2, 12, 0, 1, DateTimeKind.Utc);
        Assert.Null(accumulator.Add(Sample(1, 20, 100), start));
        Assert.Null(accumulator.Add(Sample(2, 30, 300), start.AddSeconds(5)));
        var bucket = accumulator.Add(Sample(3, 40, 500), start.AddSeconds(10));
        Assert.NotNull(bucket);
        Assert.Equal(2, bucket.SampleCount);
        Assert.Equal(20, bucket.TemperatureMin);
        Assert.Equal(30, bucket.TemperatureMax);
        Assert.Equal(25, bucket.TemperatureAverage);
        Assert.Equal(200, bucket.SmokeAverage);
    }

    [Fact]
    public void Configuration_RejectsInvalidWaterCalibration()
    {
        var configuration = new ControlConfiguration { WaterEmptyAdc = 600, WaterFullAdc = 200, WaterLowThresholdAdc = 100 };
        Assert.NotEmpty(configuration.Validate());
    }

    private static TelemetryMessage Sample(ulong sequence, double temperature, int smoke) => new()
    {
        DeviceId = "fireguard-uno-01", BootId = "boot-a", Sequence = sequence,
        EffectiveTemperatureC = temperature, RawTemperatureC = temperature,
        HumidityPercent = 50, RawSmokeAdc = smoke, EffectiveSmokeAdc = smoke,
        RawWaterAdc = 450, WaterPercent = 64, DhtValid = true, SmokeReady = true,
        RssiDbm = -48, FirmwareVersion = "test"
    };
}
