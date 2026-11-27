using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AppCoiffure.Tests;

/// <summary>
/// Démarre l'application en mémoire contre un vrai MySQL, sur une base neuve propre à chaque exécution.
/// Connexion fournie par MYSQL_TEST_CONNECTION (sans nom de base), par exemple dans la CI :
/// "server=127.0.0.1;port=3306;user=root;password=..."
/// </summary>
public class AppFactory : WebApplicationFactory<Program>
{
    public const string AdminUser = "Admin";
    public const string AdminPassword = "Test-Admin-2026!";
    public const string DemoUser = "demo";
    public const string DemoPassword = "Test-Demo-2026!";

    private readonly string _database = $"appcoiffure_test_{Guid.NewGuid():N}"[..40];

    public static string ServerConnection => Environment.GetEnvironmentVariable("MYSQL_TEST_CONNECTION");

    /// <summary>Dossier des clés Data Protection, comme le volume monté en production.</summary>
    public string KeysPath { get; } = Path.Combine(Path.GetTempPath(), $"appcoiffure-keys-{Guid.NewGuid():N}");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // UseSetting (et non ConfigureAppConfiguration) : Program.cs lit la chaîne de connexion
        // dès la création du builder, avant que ConfigureAppConfiguration ne soit appliqué.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", $"{ServerConnection.TrimEnd(';')};database={_database}");
        builder.UseSetting("Seed:AdminUserName", AdminUser);
        builder.UseSetting("Seed:AdminPassword", AdminPassword);
        builder.UseSetting("Seed:DemoUserName", DemoUser);
        builder.UseSetting("Seed:DemoPassword", DemoPassword);
        builder.UseSetting("DataProtection:KeysPath", KeysPath);
    }

    /// <summary>Client HTTPS (les cookies d'authentification sont « Secure ») qui ne suit pas les redirections.</summary>
    public HttpClient CreateHttpsClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
        HandleCookies = true,
    });

    /// <summary>Se connecte via la vraie page de connexion (avec son jeton anti-falsification).</summary>
    public async Task<HttpClient> LoginAsync(string userName, string password)
    {
        var client = CreateHttpsClient();
        var page = await client.GetStringAsync("/Identity/Account/Login");
        var response = await client.PostAsync("/Identity/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Identifiant"] = userName,
            ["Input.Password"] = password,
            ["__RequestVerificationToken"] = ExtractToken(page),
        }));
        if (response.StatusCode != HttpStatusCode.Redirect)
        {
            throw new InvalidOperationException($"Connexion de {userName} refusée (HTTP {(int)response.StatusCode}).");
        }
        return client;
    }

    public static string ExtractToken(string html) =>
        Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"").Groups[1].Value;
}
