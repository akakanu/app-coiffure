using AppCoiffure.Data;
using AppCoiffure.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AppCoiffure.Controllers;

/// <summary>
/// Espace client : rendez-vous, commentaires et galerie photo.
/// Les données sont lues à chaque requête (plus de liste statique partagée entre tous les utilisateurs),
/// et chaque modification ou suppression vérifie que l'élément appartient à l'utilisateur (ou au personnel).
/// </summary>
[Authorize]
public class EspaceClientController(
    UserManager<Utilisateur> userManager,
    IWebHostEnvironment env,
    IConfiguration configuration,
    ApplicationDbContext db) : Controller
{
    private static readonly string[] ExtensionsImage = [".jpg", ".jpeg", ".png", ".webp", ".gif"];

    private string UserId => userManager.GetUserId(User);
    private bool EstPersonnel => User.IsInRole("Admin") || User.IsInRole("Employe");

    // --- Pages ---

    public async Task<IActionResult> EspaceClient() => View("EspaceClient", await ChargerEspaceAsync());

    public async Task<IActionResult> CommentHistorique() => View(await ChargerEspaceAsync());

    public async Task<IActionResult> ReservHistorique() => View(await ChargerEspaceAsync());

    public async Task<IActionResult> Galleries() => View(await ChargerEspaceAsync());

    public async Task<IActionResult> Reservation()
    {
        await ChargerListesReservationAsync();
        return View(new Reservation());
    }

    public IActionResult Post() => View();

    public IActionResult Commentaire() => View();

    // --- Commentaires ---

    [HttpPost]
    public async Task<IActionResult> SaveComment(Commentaire comment)
    {
        if (string.IsNullOrWhiteSpace(comment.Description))
        {
            return View("Commentaire", comment);
        }

        if (comment.Id > 0)
        {
            var existant = await db.Commentaire.FindAsync(comment.Id);
            if (existant is null || !PeutModifier(existant.AuteurId))
            {
                return NotFound();
            }
            existant.Description = comment.Description;
        }
        else
        {
            db.Commentaire.Add(new Commentaire { Description = comment.Description, AuteurId = UserId });
        }

        await db.SaveChangesAsync();
        return RedirectToAction(nameof(EspaceClient));
    }

    public async Task<IActionResult> UpdateCommentaire(int id)
    {
        var existant = await db.Commentaire.FindAsync(id);
        return existant is not null && PeutModifier(existant.AuteurId) ? View("Commentaire", existant) : NotFound();
    }

    [HttpPost]
    public async Task<IActionResult> DeleteCommentaire(int id)
    {
        var existant = await db.Commentaire.FindAsync(id);
        if (existant is null || !PeutModifier(existant.AuteurId))
        {
            return NotFound();
        }
        db.Commentaire.Remove(existant);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(EspaceClient));
    }

    // --- Rendez-vous ---

    [HttpPost]
    public async Task<IActionResult> CreateRendezVous(Reservation reserv)
    {
        Reservation cible;
        if (reserv.ReservationId > 0)
        {
            cible = await db.Reservation.Include(r => r.Client).FirstOrDefaultAsync(r => r.ReservationId == reserv.ReservationId);
            if (cible is null || !PeutModifier(cible.Client?.Id))
            {
                return NotFound();
            }
        }
        else
        {
            cible = new Reservation { Client = await userManager.GetUserAsync(User) };
            db.Reservation.Add(cible);
        }

        cible.Date = reserv.Date;
        cible.Heure = reserv.Heure;
        cible.Description = reserv.Description;
        cible.Service = reserv.Service?.ServiceId > 0
            ? await db.Service.FindAsync(reserv.Service.ServiceId)
            : null;
        cible.Employe = await TrouverEmployeAsync(reserv.Employe?.Id);

        await db.SaveChangesAsync();
        return RedirectToAction(nameof(EspaceClient));
    }

    public async Task<IActionResult> UpdateRendezVous(int id)
    {
        var existant = await db.Reservation
            .Include(r => r.Client).Include(r => r.Service).Include(r => r.Employe)
            .FirstOrDefaultAsync(r => r.ReservationId == id);
        if (existant is null || !PeutModifier(existant.Client?.Id))
        {
            return NotFound();
        }
        await ChargerListesReservationAsync();
        return View("Reservation", existant);
    }

    [HttpPost]
    public async Task<IActionResult> DeleteRendezVous(int id)
    {
        var existant = await db.Reservation.Include(r => r.Client).FirstOrDefaultAsync(r => r.ReservationId == id);
        if (existant is null || !PeutModifier(existant.Client?.Id))
        {
            return NotFound();
        }
        db.Reservation.Remove(existant);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(EspaceClient));
    }

    // --- Galerie ---

    [HttpPost]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> SavePost(Post post)
    {
        if (post.File is null || post.File.Length == 0)
        {
            ModelState.AddModelError(nameof(post.File), "Choisissez une image.");
            return View("Post", post);
        }

        var maxBytes = configuration.GetValue<long?>("Uploads:MaxBytes") ?? 5 * 1024 * 1024;
        var extension = Path.GetExtension(post.File.FileName).ToLowerInvariant();
        if (!ExtensionsImage.Contains(extension) || post.File.Length > maxBytes || !post.File.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(post.File), $"Image JPG, PNG, WEBP ou GIF de {maxBytes / 1024 / 1024} Mo maximum.");
            return View("Post", post);
        }

        Post cible;
        if (post.PostId > 0)
        {
            cible = await db.Post.FindAsync(post.PostId);
            if (cible is null || !PeutModifier(cible.AuteurId))
            {
                return NotFound();
            }
        }
        else
        {
            cible = new Post { AuteurId = UserId };
            db.Post.Add(cible);
        }

        // Nom de fichier généré par le serveur : l'utilisateur ne choisit ni le nom ni l'emplacement.
        var dossier = Path.Combine(env.WebRootPath, "images", "galerie");
        Directory.CreateDirectory(dossier);
        var nomFichier = $"{Guid.NewGuid():N}{extension}";
        await using (var flux = new FileStream(Path.Combine(dossier, nomFichier), FileMode.CreateNew))
        {
            await post.File.CopyToAsync(flux);
        }

        cible.Titre = post.Titre;
        cible.Commentaire = post.Commentaire;
        cible.Image = nomFichier;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(EspaceClient));
    }

    public async Task<IActionResult> UpdatePost(int id)
    {
        var existant = await db.Post.FindAsync(id);
        return existant is not null && PeutModifier(existant.AuteurId) ? View("Post", existant) : NotFound();
    }

    [HttpPost]
    public async Task<IActionResult> DeletePost(int id)
    {
        var existant = await db.Post.FindAsync(id);
        if (existant is null || !PeutModifier(existant.AuteurId))
        {
            return NotFound();
        }
        db.Post.Remove(existant);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(EspaceClient));
    }

    // --- Utilitaires ---

    /// <summary>L'auteur peut modifier ses propres éléments ; le personnel peut tout modérer.</summary>
    private bool PeutModifier(string auteurId) => EstPersonnel || (auteurId is not null && auteurId == UserId);

    private async Task<EspaceClient> ChargerEspaceAsync()
    {
        var userId = UserId;
        var reservations = db.Reservation.Include(x => x.Service).Include(x => x.Employe).Include(x => x.Client).AsQueryable();
        if (!EstPersonnel)
        {
            // Un client ne voit que ses propres rendez-vous.
            reservations = reservations.Where(r => r.Client.Id == userId);
        }

        return new EspaceClient
        {
            Commentaires = await db.Commentaire.OrderByDescending(x => x.DateCreation).ToListAsync(),
            Reservations = await reservations.OrderByDescending(x => x.Date).ToListAsync(),
            Posts = await db.Post.Include(x => x.Employe).OrderByDescending(x => x.DateCreation).ToListAsync(),
        };
    }

    private async Task ChargerListesReservationAsync()
    {
        ViewData["Services"] = await db.Service.OrderBy(x => x.Nom).ToListAsync();
        ViewData["Employes"] = await userManager.GetUsersInRoleAsync("Employe");
    }

    private async Task<Utilisateur> TrouverEmployeAsync(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }
        var employe = await userManager.FindByIdAsync(id);
        return employe is not null && await userManager.IsInRoleAsync(employe, "Employe") ? employe : null;
    }
}
