using Microsoft.EntityFrameworkCore;
using OlympDashboard.Api.Domain;

namespace OlympDashboard.Api.Data;

public sealed class DashboardSeeder(OlympDashboardDbContext db, ILogger<DashboardSeeder> logger)
{
    private static readonly string[] FirstNames = ["Aleksey", "Mariya", "Nikita", "Sofia", "Dmitriy", "Anna", "Roman", "Elena"];
    private static readonly string[] LastNames = ["Volkov", "Ivanova", "Smirnov", "Petrova", "Kuznetsov", "Orlova", "Sokolov", "Fedorova"];
    private static readonly string[] Roles = ["Sales Manager", "Analyst", "Operator", "Supervisor"];
    private static readonly string[] ChartTypes = ["line", "bar", "area"];
    private static readonly string[] Metrics = ["deals", "revenue", "conversion", "tickets"];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await db.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        var random = new Random(125);
        var now = DateTimeOffset.UtcNow;

        var users = Enumerable.Range(1, 12)
            .Select(index =>
            {
                var firstName = FirstNames[random.Next(FirstNames.Length)];
                var lastName = LastNames[random.Next(LastNames.Length)];

                return new DashboardUser
                {
                    Id = Guid.NewGuid(),
                    FullName = $"{firstName} {lastName}",
                    Email = $"{firstName.ToLowerInvariant()}.{lastName.ToLowerInvariant()}.{index}@olymp.local",
                    Role = Roles[random.Next(Roles.Length)],
                    CreatedAt = now.AddDays(-random.Next(1, 90))
                };
            })
            .ToList();

        foreach (var user in users)
        {
            var chartCount = random.Next(1, 4);

            foreach (var chartIndex in Enumerable.Range(1, chartCount))
            {
                var metric = Metrics[random.Next(Metrics.Length)];
                var chart = new ChartDefinition
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    ModuleKey = chartIndex % 2 == 0 ? "crm-sales" : "olymp-core",
                    Title = $"{user.FullName}: {metric}",
                    ChartType = ChartTypes[random.Next(ChartTypes.Length)],
                    MetricKey = metric,
                    CreatedAt = now.AddDays(-30)
                };

                chart.Points = Enumerable.Range(0, 14)
                    .Select(dayOffset => new ChartPoint
                    {
                        Id = Guid.NewGuid(),
                        ChartDefinitionId = chart.Id,
                        BucketDate = DateOnly.FromDateTime(now.AddDays(-13 + dayOffset).Date),
                        Value = NextMetricValue(random, metric),
                        Label = $"D{dayOffset + 1}"
                    })
                    .ToList();

                user.Charts.Add(chart);
            }
        }

        db.Users.AddRange(users);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seeded Olymp dashboard database with {UserCount} users", users.Count);
    }

    private static decimal NextMetricValue(Random random, string metric) =>
        metric switch
        {
            "revenue" => random.Next(25_000, 240_000),
            "conversion" => Math.Round((decimal)(random.NextDouble() * 45 + 5), 2),
            "tickets" => random.Next(5, 95),
            _ => random.Next(1, 60)
        };
}
