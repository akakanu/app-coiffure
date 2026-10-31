using AppCoiffure.Data;
using AppCoiffure.Infrastructure;
using AppCoiffure.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AppCoiffure;

/// <summary>
/// Données initiales : rôles, compte administrateur, compte de démonstration et services du salon.
/// Idempotent : ne crée que ce qui manque.
/// </summary>
public static class DataInitializer
{
    public static readonly string[] Roles = ["Client", "Employe", "Admin"];

    public static async Task SeedAsync(IServiceProvider services, ILogger logger)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<Utilisateur>>();
        var db = services.GetRequiredService<ApplicationDbContext>();
        var seed = services.GetRequiredService<IOptions<SeedOptions>>().Value;

        foreach (var role in Roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        if (string.IsNullOrWhiteSpace(seed.AdminPassword))
        {
            logger.LogWarning("Seed:AdminPassword absent : le compte administrateur n'est pas créé.");
        }
        else
        {
            await EnsureUserAsync(userManager, logger, seed.AdminUserName, seed.AdminPassword, "Admin",
                new Utilisateur { Fonction = "Administrateur", Prenom = "Abiba", Nom = "Abiba" });
        }

        if (!string.IsNullOrWhiteSpace(seed.DemoUserName) && !string.IsNullOrWhiteSpace(seed.DemoPassword))
        {
            await EnsureUserAsync(userManager, logger, seed.DemoUserName, seed.DemoPassword, "Client",
                new Utilisateur { Fonction = "Client", Prenom = "Compte", Nom = "Démo" });
        }

        if (!await db.Service.AnyAsync())
        {
            db.Service.AddRange(
                new Service { Nom = "Rasta", Type = "Tresse" },
                new Service { Nom = "Passe-Meche", Type = "Tresse" },
                new Service { Nom = "Coupe", Type = "Coiffure" },
                new Service { Nom = "Coloration", Type = "Coiffure" },
                new Service { Nom = "Greffe", Type = "Coiffure" });
            await db.SaveChangesAsync();
        }
    }

    private static async Task EnsureUserAsync(UserManager<Utilisateur> userManager, ILogger logger,
        string userName, string password, string role, Utilisateur template)
    {
        if (await userManager.FindByNameAsync(userName) is not null)
        {
            return;
        }

        template.UserName = userName;
        var result = await userManager.CreateAsync(template, password);
        if (!result.Succeeded)
        {
            // Le mot de passe ne figure jamais dans les logs, seulement la raison du refus.
            logger.LogError("Création du compte {UserName} refusée : {Errors}", userName,
                string.Join(" ", result.Errors.Select(e => e.Description)));
            return;
        }

        await userManager.AddToRoleAsync(template, role);
        logger.LogInformation("Compte {UserName} créé avec le rôle {Role}.", userName, role);
    }
}
