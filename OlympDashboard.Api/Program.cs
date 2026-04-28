using Microsoft.EntityFrameworkCore;
using OlympDashboard.Api.Data;
using OlympDashboard.Api.Endpoints;
using OlympDashboard.Api.Integrations;
using OlympDashboard.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<OlympDashboardDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("OlympDashboard")));

builder.Services.AddScoped<DashboardSeeder>();
builder.Services.AddScoped<IDashboardQueryService, DashboardQueryService>();
builder.Services.AddScoped<IDashboardNotificationService, DashboardNotificationService>();
builder.Services.AddScoped<IModuleTelemetryService, ModuleTelemetryService>();

// CRM adapters are intentionally registered behind one interface. Any CRM module
// can provide its own ICrmDashboardModule implementation without changing endpoints.
builder.Services.AddScoped<ICrmDashboardModule, DemoCrmDashboardModule>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OlympDashboardDbContext>();
    await db.Database.EnsureCreatedAsync();

    var seeder = scope.ServiceProvider.GetRequiredService<DashboardSeeder>();
    await seeder.SeedAsync();
}

app.MapDashboardEndpoints();

app.Run();
