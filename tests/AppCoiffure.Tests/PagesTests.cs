using System.Net;
using System.Text.RegularExpressions;

namespace AppCoiffure.Tests;

/// <summary>
/// Affiche réellement chaque page avec son gabarit : détecte les erreurs Razor à l'exécution
/// (vue introuvable, gabarit sans RenderBody, modèle nul) que la compilation ne voit pas.
/// </summary>
[Collection(MySqlCollection.Name)]
public class PagesTests(AppFactory factory)
{
    [MySqlTheory]
    [InlineData("/Admin")]
    [InlineData("/Admin/GestionProduits")]
    [InlineData("/Admin/GestionEmployes")]
    [InlineData("/Admin/GestionRoles")]
    public async Task Admin_pages_render(string url)
    {
        var client = await factory.LoginAsync(AppFactory.AdminUser, AppFactory.AdminPassword);
        var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [MySqlTheory]
    [InlineData("/EspaceClient/EspaceClient")]
    [InlineData("/EspaceClient/Reservation")]
    [InlineData("/EspaceClient/ReservHistorique")]
    [InlineData("/EspaceClient/Commentaire")]
    [InlineData("/EspaceClient/CommentHistorique")]
    [InlineData("/EspaceClient/Post")]
    [InlineData("/EspaceClient/Galleries")]
    public async Task Client_pages_render(string url)
    {
        var client = await factory.LoginAsync(AppFactory.DemoUser, AppFactory.DemoPassword);
        var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [MySqlFact]
    public async Task Access_denied_page_renders()
    {
        // Les pages Identity fournies par .NET utilisaient auparavant un gabarit sans RenderBody.
        var client = await factory.LoginAsync(AppFactory.DemoUser, AppFactory.DemoPassword);
        var response = await client.GetAsync("/Identity/Account/AccessDenied");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [MySqlFact]
    public async Task Shop_products_load_without_antiforgery_token()
    {
        // Chargement AJAX de la Boutique : lecture seule en GET, donc sans jeton.
        var response = await factory.CreateHttpsClient().GetAsync("/Home/AfficherPrduits?TypeProduit=shampoing");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [MySqlTheory]
    [InlineData("/lib/jquery/dist/jquery.min.js")]
    [InlineData("/lib/bootstrap3/css/bootstrap.min.css")]
    [InlineData("/lib/bootstrap3/js/bootstrap.min.js")]
    [InlineData("/lib2/font-awesome/css/font-awesome.min.css")]
    [InlineData("/assets/css/material-dashboard.css")]
    [InlineData("/assets/js/material-dashboard.js")]
    public async Task Local_libraries_are_served(string url)
    {
        var response = await factory.CreateHttpsClient().GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [MySqlFact]
    public async Task Pages_no_longer_depend_on_retired_cdns()
    {
        var client = await factory.LoginAsync(AppFactory.AdminUser, AppFactory.AdminPassword);
        foreach (var url in new[] { "/", "/Admin", "/Identity/Account/AccessDenied" })
        {
            var html = await client.GetStringAsync(url);
            Assert.DoesNotContain("maxcdn.bootstrapcdn.com", html);
            Assert.DoesNotContain("ajax.googleapis.com", html);
            Assert.DoesNotContain("ajax.aspnetcdn.com", html);
            Assert.DoesNotContain("demo.js", html);
        }
    }

    [MySqlFact]
    public async Task Home_appointment_links_lead_to_the_real_booking_page()
    {
        var client = factory.CreateHttpsClient();
        var accueil = await client.GetStringAsync("/");

        // Le bouton « Prendre un rendez-vous » mène à la réservation de l'espace client
        // (l'ancienne section « Nous joindre » de l'accueil est en commentaire depuis 2020).
        Assert.Equal(1, Regex.Count(accueil, "href=\"/EspaceClient/Reservation\""));
        Assert.DoesNotContain("/Home/RendezVous", accueil);
        Assert.DoesNotContain("Sample pages using ASP.NET Core", accueil);

        // L'ancienne maquette n'existe plus, et un visiteur est invité à se connecter puis revient sur la réservation.
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/Home/RendezVous")).StatusCode);
        var reservation = await client.GetAsync("/EspaceClient/Reservation");
        Assert.Equal(HttpStatusCode.Redirect, reservation.StatusCode);
        Assert.Contains("ReturnUrl=%2FEspaceClient%2FReservation", reservation.Headers.Location?.ToString());
    }
}
