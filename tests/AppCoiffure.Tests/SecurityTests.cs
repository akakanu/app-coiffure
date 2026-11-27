using System.Net;
using AppCoiffure.Data;
using AppCoiffure.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace AppCoiffure.Tests;

/// <summary>
/// Vérifie le fonctionnement de base et les failles corrigées lors de la modernisation (2026).
/// Nécessite MySQL (variable MYSQL_TEST_CONNECTION) : ignoré sinon.
/// </summary>
[Collection(MySqlCollection.Name)]
public class SecurityTests(AppFactory factory)
{
    [MySqlFact]
    public async Task Health_endpoints_respond()
    {
        var client = factory.CreateHttpsClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/ready")).StatusCode);
    }

    [MySqlTheory]
    [InlineData("/")]
    [InlineData("/Boutique")]
    [InlineData("/Identity/Account/Login")]
    [InlineData("/Identity/Account/Register")]
    public async Task Public_pages_respond(string url)
    {
        var response = await factory.CreateHttpsClient().GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [MySqlTheory]
    [InlineData("/Admin")]
    [InlineData("/Admin/GestionEmployes")]
    [InlineData("/Admin/GestionProduits")]
    [InlineData("/EspaceClient/EspaceClient")]
    public async Task Protected_pages_redirect_anonymous_visitors_to_login(string url)
    {
        var response = await factory.CreateHttpsClient().GetAsync(url);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Identity/Account/Login", response.Headers.Location?.ToString());
    }

    [MySqlFact]
    public async Task Anonymous_visitor_can_no_longer_grant_admin_role()
    {
        var demo = await FindUserAsync(AppFactory.DemoUser);
        var client = factory.CreateHttpsClient();

        // Ancienne faille : un simple GET donnait le rôle Admin à n'importe quel compte.
        await client.GetAsync($"/Employe/ModifierRole?role=Admin&user={demo.Id}");
        await client.PostAsync($"/Employe/ModifierRole?role=Admin&user={demo.Id}", null);

        Assert.False(await IsInRoleAsync(AppFactory.DemoUser, "Admin"));
    }

    [MySqlFact]
    public async Task Client_cannot_open_admin_space()
    {
        var client = await factory.LoginAsync(AppFactory.DemoUser, AppFactory.DemoPassword);
        var response = await client.GetAsync("/Admin");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Identity/Account/AccessDenied", response.Headers.Location?.ToString());
    }

    [MySqlFact]
    public async Task Admin_can_log_in_and_open_admin_space()
    {
        var client = await factory.LoginAsync(AppFactory.AdminUser, AppFactory.AdminPassword);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Admin")).StatusCode);
    }

    [MySqlFact]
    public async Task Client_cannot_delete_another_clients_reservation()
    {
        int reservationId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Utilisateur>>();
            var autre = new Utilisateur { UserName = $"autre-{Guid.NewGuid():N}"[..20], Fonction = "Client" };
            await userManager.CreateAsync(autre, "Autre-Client-2026!");
            var reservation = new Reservation { Client = autre, Description = "rendez-vous d'un autre client" };
            db.Reservation.Add(reservation);
            await db.SaveChangesAsync();
            reservationId = reservation.ReservationId;
        }

        var client = await factory.LoginAsync(AppFactory.DemoUser, AppFactory.DemoPassword);
        var page = await client.GetStringAsync("/EspaceClient/Reservation");
        var response = await client.PostAsync($"/EspaceClient/DeleteRendezVous/{reservationId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = AppFactory.ExtractToken(page),
        }));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        using var verif = factory.Services.CreateScope();
        Assert.NotNull(await verif.ServiceProvider.GetRequiredService<ApplicationDbContext>().Reservation.FindAsync(reservationId));
    }

    [MySqlFact]
    public async Task Post_without_antiforgery_token_is_rejected()
    {
        var client = await factory.LoginAsync(AppFactory.AdminUser, AppFactory.AdminPassword);
        var response = await client.PostAsync("/Admin/SupprimerProduit", new FormUrlEncodedContent(new Dictionary<string, string> { ["Id"] = "1" }));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [MySqlFact]
    public async Task Data_protection_keys_are_persisted_to_the_configured_folder()
    {
        // Une page avec formulaire oblige l'application à créer sa clé de chiffrement.
        await factory.CreateHttpsClient().GetStringAsync("/Identity/Account/Login");

        Assert.NotEmpty(Directory.GetFiles(factory.KeysPath, "key-*.xml"));
    }

    [MySqlFact]
    public async Task Gallery_upload_rejects_files_that_are_not_images()
    {
        var client = await factory.LoginAsync(AppFactory.DemoUser, AppFactory.DemoPassword);
        var galerie = GalleryFiles();

        var response = await client.PostAsync("/EspaceClient/SavePost", await UploadFormAsync(client, "page.html", "text/html"));

        // Le formulaire est réaffiché avec l'erreur, sans redirection ni fichier enregistré.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Image JPG, PNG, WEBP ou GIF", await response.Content.ReadAsStringAsync());
        Assert.Equal(galerie, GalleryFiles());
    }

    [MySqlFact]
    public async Task Gallery_upload_accepts_image_type_whatever_its_case()
    {
        var client = await factory.LoginAsync(AppFactory.DemoUser, AppFactory.DemoPassword);
        var avant = GalleryFiles();

        var response = await client.PostAsync("/EspaceClient/SavePost", await UploadFormAsync(client, "photo.png", "IMAGE/PNG"));

        var nouveaux = GalleryFiles().Except(avant).ToList();
        nouveaux.ForEach(File.Delete);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Single(nouveaux);
    }

    private static async Task<MultipartFormDataContent> UploadFormAsync(HttpClient client, string fileName, string contentType)
    {
        var page = await client.GetStringAsync("/EspaceClient/Post");
        var fichier = new ByteArrayContent([0x89, 0x50, 0x4E, 0x47]);
        fichier.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
        return new MultipartFormDataContent
        {
            { new StringContent(AppFactory.ExtractToken(page)), "__RequestVerificationToken" },
            { new StringContent("Test d'envoi"), "Titre" },
            { fichier, "File", fileName },
        };
    }

    private string[] GalleryFiles()
    {
        var dossier = Path.Combine(factory.Services.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>().WebRootPath, "images", "galerie");
        return Directory.Exists(dossier) ? Directory.GetFiles(dossier) : [];
    }

    private async Task<Utilisateur> FindUserAsync(string userName)
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UserManager<Utilisateur>>().FindByNameAsync(userName);
    }

    private async Task<bool> IsInRoleAsync(string userName, string role)
    {
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Utilisateur>>();
        return await userManager.IsInRoleAsync(await userManager.FindByNameAsync(userName), role);
    }
}
