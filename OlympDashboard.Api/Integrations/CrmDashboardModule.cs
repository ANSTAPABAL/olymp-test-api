using OlympDashboard.Api.Services;

namespace OlympDashboard.Api.Integrations;

public interface ICrmDashboardModule
{
    string ModuleKey { get; }
    Task SyncAsync(IModuleTelemetryService telemetry, CancellationToken cancellationToken);
}

public sealed class DemoCrmDashboardModule(ILogger<DemoCrmDashboardModule> logger) : ICrmDashboardModule
{
    public string ModuleKey => "demo-crm";

    public async Task SyncAsync(IModuleTelemetryService telemetry, CancellationToken cancellationToken)
    {
        /*
         * CRM ADAPTER CONTRACT
         *
         * 1. This class is a replaceable adapter, not business logic.
         * 2. For Bitrix24, amoCRM, retailCRM, HubSpot, Salesforce, or an internal CRM,
         *    create another ICrmDashboardModule implementation.
         * 3. The adapter fetches external metrics, normalizes them into Olymp dashboard
         *    concepts, and writes telemetry for monitoring.
         * 4. Endpoints and dashboard UI do not need to know which CRM is connected.
         */
        logger.LogInformation("Started CRM sync for module {ModuleKey}", ModuleKey);

        await telemetry.TrackAsync(
            ModuleKey,
            "crm.sync.completed",
            "info",
            new { importedDeals = 42, importedUsers = 12 },
            cancellationToken);
    }
}
