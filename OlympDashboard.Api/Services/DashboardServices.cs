using Microsoft.EntityFrameworkCore;
using OlympDashboard.Api.Data;
using OlympDashboard.Api.Domain;

namespace OlympDashboard.Api.Services;

public interface IDashboardQueryService
{
    Task<IReadOnlyList<UserDashboardDto>> GetDashboardsAsync(CancellationToken cancellationToken);
    Task<UserDashboardDto?> GetDashboardByUserIdAsync(Guid userId, CancellationToken cancellationToken);
}

public sealed class DashboardQueryService(OlympDashboardDbContext db) : IDashboardQueryService
{
    public async Task<IReadOnlyList<UserDashboardDto>> GetDashboardsAsync(CancellationToken cancellationToken) =>
        await db.Users
            .AsNoTracking()
            .Include(user => user.Charts)
            .ThenInclude(chart => chart.Points)
            .OrderBy(user => user.FullName)
            .Select(user => UserDashboardDto.FromEntity(user))
            .ToListAsync(cancellationToken);

    public async Task<UserDashboardDto?> GetDashboardByUserIdAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.Users
            .AsNoTracking()
            .Include(user => user.Charts)
            .ThenInclude(chart => chart.Points)
            .Where(user => user.Id == userId)
            .Select(user => UserDashboardDto.FromEntity(user))
            .FirstOrDefaultAsync(cancellationToken);
}

public interface IDashboardNotificationService
{
    Task<NotificationDto> SendAsync(Guid userId, SendNotificationRequest request, CancellationToken cancellationToken);
}

public sealed class DashboardNotificationService(
    OlympDashboardDbContext db,
    ILogger<DashboardNotificationService> logger) : IDashboardNotificationService
{
    public async Task<NotificationDto> SendAsync(Guid userId, SendNotificationRequest request, CancellationToken cancellationToken)
    {
        var userExists = await db.Users.AnyAsync(user => user.Id == userId, cancellationToken);
        if (!userExists)
        {
            throw new InvalidOperationException($"User {userId} was not found.");
        }

        var notification = new NotificationMessage
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Channel = request.Channel,
            Subject = request.Subject,
            Body = request.Body,
            Status = "sent",
            CreatedAt = DateTimeOffset.UtcNow,
            SentAt = DateTimeOffset.UtcNow
        };

        db.Notifications.Add(notification);
        await db.SaveChangesAsync(cancellationToken);

        // In production this is the place for Telegram, email, push, SMS, CRM task, or webhook.
        logger.LogInformation(
            "Notification {NotificationId} sent to user {UserId} by {Channel}",
            notification.Id,
            userId,
            notification.Channel);

        return NotificationDto.FromEntity(notification);
    }
}

public interface IModuleTelemetryService
{
    Task TrackAsync(string moduleKey, string eventName, string severity, object payload, CancellationToken cancellationToken);
}

public sealed class ModuleTelemetryService(
    OlympDashboardDbContext db,
    ILogger<ModuleTelemetryService> logger) : IModuleTelemetryService
{
    public async Task TrackAsync(string moduleKey, string eventName, string severity, object payload, CancellationToken cancellationToken)
    {
        var correlationId = Guid.NewGuid().ToString("N");
        var payloadJson = System.Text.Json.JsonSerializer.Serialize(payload);

        db.TelemetryEvents.Add(new ModuleTelemetryEvent
        {
            Id = Guid.NewGuid(),
            ModuleKey = moduleKey,
            EventName = eventName,
            Severity = severity,
            CorrelationId = correlationId,
            PayloadJson = payloadJson,
            CreatedAt = DateTimeOffset.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Module event {EventName} from {ModuleKey}; severity={Severity}; correlationId={CorrelationId}",
            eventName,
            moduleKey,
            severity,
            correlationId);
    }
}

public sealed record UserDashboardDto(Guid UserId, string FullName, string Email, string Role, IReadOnlyList<ChartDto> Charts)
{
    public static UserDashboardDto FromEntity(DashboardUser user) =>
        new(
            user.Id,
            user.FullName,
            user.Email,
            user.Role,
            user.Charts
                .OrderBy(chart => chart.Title)
                .Select(ChartDto.FromEntity)
                .ToList());
}

public sealed record ChartDto(Guid ChartId, string ModuleKey, string Title, string ChartType, string MetricKey, IReadOnlyList<ChartPointDto> Points)
{
    public static ChartDto FromEntity(ChartDefinition chart) =>
        new(
            chart.Id,
            chart.ModuleKey,
            chart.Title,
            chart.ChartType,
            chart.MetricKey,
            chart.Points
                .OrderBy(point => point.BucketDate)
                .Select(point => new ChartPointDto(point.BucketDate, point.Value, point.Label))
                .ToList());
}

public sealed record ChartPointDto(DateOnly Date, decimal Value, string Label);

public sealed record SendNotificationRequest(string Channel, string Subject, string Body);

public sealed record NotificationDto(Guid Id, Guid UserId, string Channel, string Subject, string Status, DateTimeOffset? SentAt)
{
    public static NotificationDto FromEntity(NotificationMessage notification) =>
        new(notification.Id, notification.UserId, notification.Channel, notification.Subject, notification.Status, notification.SentAt);
}
