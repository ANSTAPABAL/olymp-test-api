using Microsoft.EntityFrameworkCore;
using OlympDashboard.Api.Domain;

namespace OlympDashboard.Api.Data;

public sealed class OlympDashboardDbContext(DbContextOptions<OlympDashboardDbContext> options) : DbContext(options)
{
    public DbSet<DashboardUser> Users => Set<DashboardUser>();
    public DbSet<ChartDefinition> Charts => Set<ChartDefinition>();
    public DbSet<ChartPoint> ChartPoints => Set<ChartPoint>();
    public DbSet<NotificationMessage> Notifications => Set<NotificationMessage>();
    public DbSet<ModuleTelemetryEvent> TelemetryEvents => Set<ModuleTelemetryEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DashboardUser>(entity =>
        {
            entity.HasKey(user => user.Id);
            entity.HasIndex(user => user.Email).IsUnique();
            entity.Property(user => user.FullName).HasMaxLength(120);
            entity.Property(user => user.Email).HasMaxLength(180);
            entity.Property(user => user.Role).HasMaxLength(60);
        });

        modelBuilder.Entity<ChartDefinition>(entity =>
        {
            entity.HasKey(chart => chart.Id);
            entity.Property(chart => chart.ModuleKey).HasMaxLength(80);
            entity.Property(chart => chart.Title).HasMaxLength(160);
            entity.Property(chart => chart.ChartType).HasMaxLength(40);
            entity.Property(chart => chart.MetricKey).HasMaxLength(80);
            entity.HasMany(chart => chart.Points)
                .WithOne(point => point.ChartDefinition)
                .HasForeignKey(point => point.ChartDefinitionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ChartPoint>(entity =>
        {
            entity.HasKey(point => point.Id);
            entity.Property(point => point.Value).HasPrecision(18, 2);
            entity.Property(point => point.Label).HasMaxLength(80);
        });

        modelBuilder.Entity<NotificationMessage>(entity =>
        {
            entity.HasKey(notification => notification.Id);
            entity.Property(notification => notification.Channel).HasMaxLength(40);
            entity.Property(notification => notification.Subject).HasMaxLength(160);
            entity.Property(notification => notification.Status).HasMaxLength(40);
        });

        modelBuilder.Entity<ModuleTelemetryEvent>(entity =>
        {
            entity.HasKey(log => log.Id);
            entity.HasIndex(log => log.CorrelationId);
            entity.Property(log => log.ModuleKey).HasMaxLength(80);
            entity.Property(log => log.EventName).HasMaxLength(120);
            entity.Property(log => log.Severity).HasMaxLength(30);
            entity.Property(log => log.CorrelationId).HasMaxLength(120);
        });
    }
}
