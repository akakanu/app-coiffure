namespace AppCoiffure.Infrastructure;

/// <summary>
/// Comptes créés au démarrage. Les mots de passe viennent de la configuration
/// (user-secrets en développement, variables d'environnement Seed__* en production),
/// jamais du code.
/// </summary>
public class SeedOptions
{
    public const string SectionName = "Seed";

    public string AdminUserName { get; set; } = "Admin";

    /// <summary>Vide : le compte administrateur n'est pas créé (avertissement dans les logs).</summary>
    public string AdminPassword { get; set; } = "";

    /// <summary>Compte client de démonstration (portfolio). Vide : non créé.</summary>
    public string DemoUserName { get; set; } = "";

    public string DemoPassword { get; set; } = "";
}
