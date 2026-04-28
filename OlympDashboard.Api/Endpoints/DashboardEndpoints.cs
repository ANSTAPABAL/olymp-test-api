using Microsoft.EntityFrameworkCore;
using OlympDashboard.Api.Data;
using OlympDashboard.Api.Integrations;
using OlympDashboard.Api.Services;

namespace OlympDashboard.Api.Endpoints;

public static class DashboardEndpoints
{
    public static IEndpointRouteBuilder MapDashboardEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/dashboard").WithTags("Olymp Dashboard");

        group.MapGet("/users", async (IDashboardQueryService dashboards, CancellationToken ct) =>
            Results.Ok(await dashboards.GetDashboardsAsync(ct)));

        group.MapGet("/users/{userId:guid}", async (Guid userId, IDashboardQueryService dashboards, CancellationToken ct) =>
        {
            var dashboard = await dashboards.GetDashboardByUserIdAsync(userId, ct);
            return dashboard is null ? Results.NotFound() : Results.Ok(dashboard);
        });

        group.MapPost("/users/{userId:guid}/notifications", async (
            Guid userId,
            SendNotificationRequest request,
            IDashboardNotificationService notifications,
            CancellationToken ct) =>
        {
            try
            {
                return Results.Ok(await notifications.SendAsync(userId, request, ct));
            }
            catch (InvalidOperationException error)
            {
                return Results.NotFound(new { error.Message });
            }
        });

        group.MapPost("/modules/{moduleKey}/events", async (
            string moduleKey,
            ModuleEventRequest request,
            IModuleTelemetryService telemetry,
            CancellationToken ct) =>
        {
            await telemetry.TrackAsync(moduleKey, request.EventName, request.Severity, request.Payload, ct);
            return Results.Accepted();
        });

        group.MapPost("/crm/sync", async (
            IEnumerable<ICrmDashboardModule> modules,
            IModuleTelemetryService telemetry,
            CancellationToken ct) =>
        {
            foreach (var module in modules)
            {
                await module.SyncAsync(telemetry, ct);
            }

            return Results.Ok(new { syncedModules = modules.Select(module => module.ModuleKey).ToArray() });
        });

        group.MapGet("/telemetry", async (OlympDashboardDbContext db, CancellationToken ct) =>
            Results.Ok(await db.TelemetryEvents
                .AsNoTracking()
                .OrderByDescending(log => log.CreatedAt)
                .Take(50)
                .ToListAsync(ct)));

        return app;
    }
}

public sealed record ModuleEventRequest(string EventName, string Severity, object Payload);
