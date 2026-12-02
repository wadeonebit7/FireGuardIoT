using FireGuardIoT.Models;

namespace FireGuardIoT.Services;

public sealed class TelemetryAccumulator
{
    private readonly object _gate = new();
    private Accumulator? _current;

    public TelemetryBucket? Add(TelemetryMessage sample, DateTime receivedAtUtc)
    {
        lock (_gate)
        {
            var start = new DateTime(receivedAtUtc.Ticks - receivedAtUtc.Ticks % TimeSpan.FromSeconds(10).Ticks, DateTimeKind.Utc);
            TelemetryBucket? completed = null;
            if (_current is not null && (_current.DeviceId != sample.DeviceId || _current.Start != start))
            {
                completed = _current.ToBucket();
                _current = null;
            }
            _current ??= new Accumulator(sample.DeviceId, start);
            _current.Add(sample);
            return completed;
        }
    }

    private sealed class Accumulator(string deviceId, DateTime start)
    {
        public string DeviceId { get; } = deviceId;
        public DateTime Start { get; } = start;
        private readonly List<double> _temperatures = [];
        private readonly List<double> _humidities = [];
        private readonly List<int> _smoke = [];
        private readonly List<double> _water = [];
        private bool _emergency;
        private bool _pump;

        public void Add(TelemetryMessage x)
        {
            if (x.EffectiveTemperatureC is double t) _temperatures.Add(t);
            if (x.HumidityPercent is double h) _humidities.Add(h);
            _smoke.Add(x.EffectiveSmokeAdc);
            _water.Add(x.WaterPercent);
            _emergency = x.Emergency;
            _pump = x.PumpOn;
        }

        public TelemetryBucket ToBucket() => new()
        {
            DeviceId = DeviceId,
            BucketStartUtc = Start,
            SampleCount = _smoke.Count,
            TemperatureMin = _temperatures.Count == 0 ? null : _temperatures.Min(),
            TemperatureMax = _temperatures.Count == 0 ? null : _temperatures.Max(),
            TemperatureAverage = _temperatures.Count == 0 ? null : _temperatures.Average(),
            HumidityMin = _humidities.Count == 0 ? null : _humidities.Min(),
            HumidityMax = _humidities.Count == 0 ? null : _humidities.Max(),
            HumidityAverage = _humidities.Count == 0 ? null : _humidities.Average(),
            SmokeMin = _smoke.Min(), SmokeMax = _smoke.Max(), SmokeAverage = _smoke.Average(),
            WaterMin = _water.Min(), WaterMax = _water.Max(), WaterAverage = _water.Average(),
            Emergency = _emergency, PumpOn = _pump
        };
    }
}
