using FireGuardIoT.Data;
using FireGuardIoT.Models;
using FireGuardIoT.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text;

namespace FireGuardIoT.Controllers;

[Authorize(Policy = "AdminOnly")]
[Route("admin")]
public sealed class AdminController(AppDbContext db, DeviceStateService state, IDeviceCommandPublisher publisher, IConfiguration configuration) : Controller
{
    private string DeviceId => configuration["FireGuard:DeviceId"] ?? "fireguard-uno-01";

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var config = await GetConfigurationAsync();
        return View(new AdminDashboardViewModel
        {
            PublicState = state.GetPublicState(), TechnicalState = state.GetTechnicalState(), Configuration = config,
            RecentEvents = await db.Events.OrderByDescending(x => x.OccurredAtUtc).Take(8).ToListAsync(),
            RecentAudit = await db.AuditLogs.OrderByDescending(x => x.OccurredAtUtc).Take(8).ToListAsync()
        });
    }

    [HttpPost("control"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Control(ControlUpdateModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        if (model.PumpMode == PumpMode.ForcedOff && state.GetPublicState().Emergency && !model.ConfirmForcedOffDuringEmergency)
            return BadRequest(new { error = "Debe confirmar el apagado forzado durante una emergencia." });
        var config = await GetConfigurationAsync();
        config.PumpMode = model.PumpMode;
        config.TemperatureSimulationEnabled = model.TemperatureSimulationEnabled;
        config.SimulatedTemperatureC = model.SimulatedTemperatureC;
        config.SmokeSimulationEnabled = model.SmokeSimulationEnabled;
        config.SimulatedSmokeAdc = model.SimulatedSmokeAdc;
        config.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        try
        {
            var command = await publisher.PublishConfigurationAsync(config, User.Identity?.Name ?? "admin", "ControlUpdated", cancellationToken);
            return Ok(new { commandId = command.CommandId, status = command.Status });
        }
        catch (InvalidOperationException ex) { return StatusCode(503, new { error = ex.Message }); }
    }

    [HttpPost("configuration"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Configuration(ThresholdUpdateModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);
        if (model.WaterFullAdc <= model.WaterEmptyAdc || model.WaterLowThresholdAdc < model.WaterEmptyAdc || model.WaterLowThresholdAdc > model.WaterFullAdc)
            return BadRequest(new { error = "La calibración debe cumplir: vacío < umbral bajo < lleno." });
        var config = await GetConfigurationAsync();
        config.TemperatureThresholdC = model.TemperatureThresholdC;
        config.SmokeThresholdAdc = model.SmokeThresholdAdc;
        config.WaterLowThresholdAdc = model.WaterLowThresholdAdc;
        config.WaterEmptyAdc = model.WaterEmptyAdc;
        config.WaterFullAdc = model.WaterFullAdc;
        config.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        try
        {
            var command = await publisher.PublishConfigurationAsync(config, User.Identity?.Name ?? "admin", "ThresholdsUpdated", cancellationToken);
            return Ok(new { commandId = command.CommandId, status = command.Status });
        }
        catch (InvalidOperationException ex) { return StatusCode(503, new { error = ex.Message }); }
    }

    [HttpGet("history")]
    public async Task<IActionResult> History(int page = 1, string? type = null)
    {
        page = Math.Max(1, page);
        const int size = 50;
        var telemetryQuery = db.TelemetryBuckets.AsNoTracking().Where(x => x.DeviceId == DeviceId);
        var eventQuery = db.Events.AsNoTracking().Where(x => x.DeviceId == DeviceId);
        if (!string.IsNullOrWhiteSpace(type)) eventQuery = eventQuery.Where(x => x.Type == type);
        var count = await telemetryQuery.CountAsync();
        return View(new HistoryViewModel
        {
            Telemetry = await telemetryQuery.OrderByDescending(x => x.BucketStartUtc).Skip((page - 1) * size).Take(size).ToListAsync(),
            Events = await eventQuery.OrderByDescending(x => x.OccurredAtUtc).Take(100).ToListAsync(),
            Page = page, TotalPages = Math.Max(1, (int)Math.Ceiling(count / (double)size)), Type = type
        });
    }

    [HttpGet("history.csv")]
    public async Task<IActionResult> ExportCsv()
    {
        var rows = await db.TelemetryBuckets.AsNoTracking().Where(x => x.DeviceId == DeviceId)
            .OrderByDescending(x => x.BucketStartUtc).Take(10_000).ToListAsync();
        var csv = new StringBuilder("fecha_utc,muestras,temp_min,temp_max,temp_prom,hum_prom,humo_prom,agua_prom,emergencia,bomba\n");
        foreach (var x in rows)
            csv.AppendLine(string.Join(',', x.BucketStartUtc.ToString("O"), x.SampleCount,
                F(x.TemperatureMin), F(x.TemperatureMax), F(x.TemperatureAverage), F(x.HumidityAverage),
                F(x.SmokeAverage), F(x.WaterAverage), x.Emergency, x.PumpOn));
        return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(), "text/csv", $"fireguard-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    private async Task<ControlConfiguration> GetConfigurationAsync()
    {
        var item = await db.ControlConfigurations.SingleOrDefaultAsync(x => x.DeviceId == DeviceId);
        if (item is not null) return item;
        item = new ControlConfiguration { DeviceId = DeviceId };
        db.ControlConfigurations.Add(item);
        await db.SaveChangesAsync();
        return item;
    }

    private static string F(double? value) => value?.ToString("0.##", CultureInfo.InvariantCulture) ?? "";
}
