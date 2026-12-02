using FireGuardIoT.Data;
using FireGuardIoT.Hubs;
using FireGuardIoT.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Protocol;
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;

namespace FireGuardIoT.Services;

public interface IDeviceCommandPublisher
{
    Task<DeviceCommand> PublishConfigurationAsync(ControlConfiguration configuration, string actor, string action, CancellationToken cancellationToken = default);
}

public sealed class MqttWorker : BackgroundService, IDeviceCommandPublisher
{
    private readonly IConfiguration _configuration;
    private readonly IDbContextFactory<AppDbContext> _dbFactory;
    private readonly DeviceStateService _state;
    private readonly TelemetryAccumulator _accumulator;
    private readonly IHubContext<TelemetryHub> _hub;
    private readonly ILogger<MqttWorker> _logger;
    private readonly IMqttClient _client;
    private readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);
    private readonly ConcurrentDictionary<string, (string BootId, ulong Sequence)> _sequences = new();
    private DateTime _lastDesiredStateSyncUtc = DateTime.MinValue;

    public MqttWorker(IConfiguration configuration, IDbContextFactory<AppDbContext> dbFactory,
        DeviceStateService state, TelemetryAccumulator accumulator, IHubContext<TelemetryHub> hub,
        ILogger<MqttWorker> logger)
    {
        _configuration = configuration;
        _dbFactory = dbFactory;
        _state = state;
        _accumulator = accumulator;
        _hub = hub;
        _logger = logger;
        _client = new MqttFactory().CreateMqttClient();
        _client.ApplicationMessageReceivedAsync += OnMessageAsync;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var delay = TimeSpan.FromSeconds(1);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!_client.IsConnected)
                {
                    await _client.ConnectAsync(BuildOptions(), stoppingToken);
                    await _client.SubscribeAsync(new MqttClientSubscribeOptionsBuilder()
                        .WithTopicFilter("fireguard/+/telemetry", MqttQualityOfServiceLevel.AtMostOnce)
                        .WithTopicFilter("fireguard/+/ack", MqttQualityOfServiceLevel.AtLeastOnce)
                        .Build(), stoppingToken);
                    _logger.LogInformation("Conectado al broker MQTT {Host}", _configuration["Mqtt:Host"]);
                    delay = TimeSpan.FromSeconds(1);
                }
                if (DateTime.UtcNow - _lastDesiredStateSyncUtc >= TimeSpan.FromSeconds(10))
                {
                    await PublishDesiredStateHeartbeatAsync(stoppingToken);
                    _lastDesiredStateSyncUtc = DateTime.UtcNow;
                }
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "MQTT desconectado; reintento en {Delay}s", delay.TotalSeconds);
                await Task.Delay(delay, stoppingToken);
                delay = TimeSpan.FromSeconds(Math.Min(30, delay.TotalSeconds * 2));
            }
        }
    }

    private MqttClientOptions BuildOptions()
    {
        var builder = new MqttClientOptionsBuilder()
            .WithClientId(_configuration["Mqtt:ClientId"] ?? "fireguard-backend")
            .WithTcpServer(_configuration["Mqtt:Host"] ?? "localhost", _configuration.GetValue("Mqtt:Port", 1883))
            .WithCredentials(
                _configuration["Mqtt:Username"] ?? throw new InvalidOperationException("Falta Mqtt__Username."),
                _configuration["Mqtt:Password"] ?? throw new InvalidOperationException("Falta Mqtt__Password."))
            .WithCleanSession();
        if (_configuration.GetValue("Mqtt:UseTls", false))
            builder.WithTlsOptions(options => options.UseTls());
        return builder.Build();
    }

    private async Task OnMessageAsync(MqttApplicationMessageReceivedEventArgs args)
    {
        try
        {
            var topic = args.ApplicationMessage.Topic;
            var payload = Encoding.UTF8.GetString(args.ApplicationMessage.PayloadSegment);
            if (topic.EndsWith("/telemetry", StringComparison.Ordinal))
            {
                var telemetry = JsonSerializer.Deserialize<TelemetryMessage>(payload, _json);
                if (telemetry is not null) await HandleTelemetryAsync(telemetry);
            }
            else if (topic.EndsWith("/ack", StringComparison.Ordinal))
            {
                var ack = JsonSerializer.Deserialize<CommandAcknowledgement>(payload, _json);
                if (ack is not null) await HandleAckAsync(ack);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Mensaje MQTT inválido en {Topic}", args.ApplicationMessage.Topic);
        }
    }

    private async Task HandleTelemetryAsync(TelemetryMessage telemetry)
    {
        if (string.IsNullOrWhiteSpace(telemetry.DeviceId) || string.IsNullOrWhiteSpace(telemetry.BootId)) return;
        if (_sequences.TryGetValue(telemetry.DeviceId, out var last) && last.BootId == telemetry.BootId && telemetry.Sequence <= last.Sequence) return;
        _sequences[telemetry.DeviceId] = (telemetry.BootId, telemetry.Sequence);

        var (state, emergencyChanged) = _state.Update(telemetry);
        await using var db = await _dbFactory.CreateDbContextAsync();
        var existing = await db.DeviceStates.SingleOrDefaultAsync(x => x.DeviceId == telemetry.DeviceId);
        if (existing is null) db.DeviceStates.Add(state);
        else
        {
            state.Id = existing.Id;
            db.Entry(existing).CurrentValues.SetValues(state);
        }

        var completed = _accumulator.Add(telemetry, state.ReceivedAtUtc);
        if (completed is not null && !await db.TelemetryBuckets.AnyAsync(x => x.DeviceId == completed.DeviceId && x.BucketStartUtc == completed.BucketStartUtc))
            db.TelemetryBuckets.Add(completed);

        if (emergencyChanged)
            db.Events.Add(new FireGuardEvent
            {
                DeviceId = telemetry.DeviceId, OccurredAtUtc = state.ReceivedAtUtc,
                Type = telemetry.Emergency ? "EmergencyStarted" : "EmergencyCleared",
                Severity = telemetry.Emergency ? "Critical" : "Info",
                Message = telemetry.Emergency ? "Emergencia detectada por el dispositivo." : "La condición de emergencia terminó."
            });

        await db.SaveChangesAsync();
        await _hub.Clients.All.SendAsync("telemetry", _state.GetPublicState());
        await _hub.Clients.Group("admin").SendAsync("technicalTelemetry", state);
    }

    private async Task HandleAckAsync(CommandAcknowledgement ack)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var command = await db.DeviceCommands.SingleOrDefaultAsync(x => x.CommandId == ack.CommandId && x.DeviceId == ack.DeviceId);
        if (command is null) return;
        command.AcknowledgedAtUtc = DateTime.UtcNow;
        command.Status = ack.Status;
        db.AuditLogs.Add(new AuditLog
        {
            OccurredAtUtc = DateTime.UtcNow, Actor = ack.DeviceId, DeviceId = ack.DeviceId,
            Action = "CommandAcknowledged", CommandId = ack.CommandId, Detail = ack.Message ?? ack.Status
        });
        await db.SaveChangesAsync();
        await _hub.Clients.Group("admin").SendAsync("commandAcknowledged", ack);
    }

    public async Task<DeviceCommand> PublishConfigurationAsync(ControlConfiguration configuration, string actor, string action, CancellationToken cancellationToken = default)
    {
        var commandId = Guid.NewGuid().ToString("N");
        var envelope = new DeviceCommandEnvelope(commandId, 30_000, configuration.PumpMode.ToString(),
            configuration.TemperatureSimulationEnabled, configuration.SimulatedTemperatureC,
            configuration.SmokeSimulationEnabled, configuration.SimulatedSmokeAdc,
            configuration.TemperatureThresholdC, configuration.SmokeThresholdAdc,
            configuration.WaterLowThresholdAdc, configuration.WaterEmptyAdc, configuration.WaterFullAdc);
        var payload = JsonSerializer.Serialize(envelope, _json);
        var command = new DeviceCommand
        {
            CommandId = commandId, DeviceId = configuration.DeviceId,
            IssuedAtUtc = DateTime.UtcNow, ExpiresAtUtc = DateTime.UtcNow.AddSeconds(30),
            Kind = action, PayloadJson = payload, Status = _client.IsConnected ? "Published" : "Pending"
        };

        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        db.DeviceCommands.Add(command);
        db.AuditLogs.Add(new AuditLog
        {
            OccurredAtUtc = DateTime.UtcNow, Actor = actor, DeviceId = configuration.DeviceId,
            Action = action, CommandId = commandId, Detail = payload
        });
        await db.SaveChangesAsync(cancellationToken);

        if (!_client.IsConnected) throw new InvalidOperationException("El broker MQTT no está conectado. La configuración quedó guardada, pero no fue enviada.");
        var message = new MqttApplicationMessageBuilder()
            .WithTopic($"fireguard/{configuration.DeviceId}/commands")
            .WithPayload(payload)
            .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
            .Build();
        await _client.PublishAsync(message, cancellationToken);
        return command;
    }

    private async Task PublishDesiredStateHeartbeatAsync(CancellationToken cancellationToken)
    {
        if (!_client.IsConnected) return;
        await using var db = await _dbFactory.CreateDbContextAsync(cancellationToken);
        var configurations = await db.ControlConfigurations.AsNoTracking().ToListAsync(cancellationToken);
        foreach (var configuration in configurations)
        {
            var envelope = new DeviceCommandEnvelope("sync", 30_000, configuration.PumpMode.ToString(),
                configuration.TemperatureSimulationEnabled, configuration.SimulatedTemperatureC,
                configuration.SmokeSimulationEnabled, configuration.SimulatedSmokeAdc,
                configuration.TemperatureThresholdC, configuration.SmokeThresholdAdc,
                configuration.WaterLowThresholdAdc, configuration.WaterEmptyAdc, configuration.WaterFullAdc);
            var message = new MqttApplicationMessageBuilder()
                .WithTopic($"fireguard/{configuration.DeviceId}/commands")
                .WithPayload(JsonSerializer.Serialize(envelope, _json))
                .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                .Build();
            await _client.PublishAsync(message, cancellationToken);
        }
    }
}
