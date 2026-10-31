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
