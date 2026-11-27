using AppCoiffure.Data;
using AppCoiffure.Infrastructure;
using AppCoiffure.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// HEALTHCHECK Docker : « dotnet AppCoiffure.dll healthcheck » interroge l'instance en cours, puis s'arrête.
if (args is [HealthProbe.Argument])
{
    using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
    return await HealthProbe.RunAsync(probe, HealthProbe.ReadyUrl(Environment.GetEnvironmentVariable("ASPNETCORE_HTTP_PORTS")));
}

var builder = WebApplication.CreateBuilder(args);

// En production (conteneur) : une ligne JSON par log, lisible par « docker logs ».
if (!builder.Environment.IsDevelopment())
{
    builder.Logging.ClearProviders();
    builder.Logging.AddJsonConsole();
}

// --- Base de données (MySQL, pilote officiel d'Oracle) ---
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection manquant. En local : dotnet user-secrets ; en production : ConnectionStrings__DefaultConnection (voir README).");
}
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseMySQL(connectionString));

// --- Identité : comptes, rôles (Client, Employe, Admin) ---
builder.Services.AddIdentity<Utilisateur, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders()
    .AddDefaultUI();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});

// --- Clés de chiffrement des cookies et des jetons anti-falsification ---
// Persistées dans un volume : sans cela, chaque redéploiement déconnecte tout le monde
// et invalide les formulaires ouverts.
var keysPath = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrWhiteSpace(keysPath))
{
    builder.Services.AddDataProtection()
        .SetApplicationName("AppCoiffure")
        .PersistKeysToFileSystem(new DirectoryInfo(keysPath));
}

builder.Services.AddTransient<IEmailSender, LoggingEmailSender>();
builder.Services.Configure<SeedOptions>(builder.Configuration.GetSection(SeedOptions.SectionName));

// --- MVC : jeton anti-falsification vérifié sur toutes les requêtes POST ---
builder.Services.AddControllersWithViews(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddRazorPages();

// --- Derrière Caddy : le TLS est terminé en amont ---
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // L'IP de Caddy (réseau Docker) n'est pas connue à l'avance ; seul Caddy atteint le conteneur.
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// --- Santé : /health/live (processus) et /health/ready (MySQL joignable et authentifié) ---
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("mysql", tags: ["ready"]);

var app = builder.Build();

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    // Pas de UseHttpsRedirection ni de UseHsts : Caddy s'en charge (une redirection ici bouclerait).
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") }).AllowAnonymous();

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

await DatabaseStartup.InitializeAsync(app.Services, app.Lifetime.ApplicationStopping);

await app.RunAsync();
return 0;

// Rend la classe accessible aux tests d'intégration (WebApplicationFactory).
public partial class Program;
