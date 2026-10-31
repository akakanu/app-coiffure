using AppCoiffure.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AppCoiffure.Infrastructure;

/// <summary>
/// Sonde « ready » : MySQL répond ET accepte les identifiants de l'application
/// (ouvrir une connexion MySQL exige l'authentification).
/// </summary>
public class DatabaseHealthCheck(ApplicationDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(3));
        try
        {
            return await db.Database.CanConnectAsync(cts.Token)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("MySQL injoignable.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("MySQL injoignable.", ex);
        }
    }
}
