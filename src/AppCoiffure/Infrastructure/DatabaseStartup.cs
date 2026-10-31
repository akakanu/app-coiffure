using AppCoiffure.Data;
using Microsoft.EntityFrameworkCore;

namespace AppCoiffure.Infrastructure;

/// <summary>
/// Au démarrage : applique les migrations (en attendant que MySQL soit prêt), puis crée les données initiales.
/// Remplace l'ancien EnsureCreated() du constructeur du DbContext, qui contournait les migrations.
/// </summary>
public static class DatabaseStartup
{
    private const int MaxAttempts = 20;
    private static readonly TimeSpan Delay = TimeSpan.FromSeconds(3);

    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseStartup));
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await db.Database.MigrateAsync(cancellationToken);
                logger.LogInformation("Migrations de la base appliquées.");
                break;
            }
            catch (Exception ex) when (attempt < MaxAttempts && !cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning("MySQL pas encore prêt (tentative {Attempt}/{Max}) : {Message}", attempt, MaxAttempts, ex.Message);
                await Task.Delay(Delay, cancellationToken);
            }
        }

        await DataInitializer.SeedAsync(scope.ServiceProvider, logger);
    }
}
