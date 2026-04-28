namespace OlympDashboard.Api.Domain;

public sealed class DashboardUser
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }

    public List<ChartDefinition> Charts { get; set; } = [];
    public List<NotificationMessage> Notifications { get; set; } = [];
}

public sealed class ChartDefinition
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string ModuleKey { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string ChartType { get; set; } = string.Empty;
    public string MetricKey { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }

    public DashboardUser? User { get; set; }
    public List<ChartPoint> Points { get; set; } = [];
}

public sealed class ChartPoint
{
    public Guid Id { get; set; }
    public Guid ChartDefinitionId { get; set; }
    public DateOnly BucketDate { get; set; }
    public decimal Value { get; set; }
    public string Label { get; set; } = string.Empty;

    public ChartDefinition? ChartDefinition { get; set; }
}

public sealed class NotificationMessage
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Channel { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }

    public DashboardUser? User { get; set; }
}

public sealed class ModuleTelemetryEvent
{
    public Guid Id { get; set; }
    public string ModuleKey { get; set; } = string.Empty;
    public string EventName { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string CorrelationId { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = "{}";
    public DateTimeOffset CreatedAt { get; set; }
}
