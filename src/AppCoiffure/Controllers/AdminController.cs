using AppCoiffure.Data;
using AppCoiffure.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AppCoiffure.Controllers;

/// <summary>Espace de gestion du salon : réservé au personnel (administrateur et employés).</summary>
[Authorize(Roles = "Admin,Employe")]
public class AdminController(
    ApplicationDbContext db,
    UserManager<Utilisateur> userManager,
    ILogger<AdminController> logger) : Controller
{
    public async Task<IActionResult> Index()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var model = new UserModelView
        {
            Reservations = await db.Reservation
                .Include(x => x.Client)
                .Where(x => x.Employe.Id == user.Id)
                .ToListAsync(),
            Messages = await db.Message
                .Where(x => x.Date >= user.DateDerniereConnexion)
                .Include(x => x.Client)
                .Include(x => x.Employe)
                .ToListAsync(),
        };
        return View(model);
    }

    [Authorize(Roles = "Admin")]
    public IActionResult GestionRoles() => View();

    [Authorize(Roles = "Admin")]
    public IActionResult GestionEmployes() => View();

    public IActionResult GestionProduits() => View();

    [HttpPost]
    public async Task<IActionResult> AjouterProduit(Produit produit)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest();
        }
        db.Produit.Add(produit);
        await db.SaveChangesAsync();
        return Ok();
    }

    [HttpPost]
    public async Task<IActionResult> ModifierProduit(Produit produit)
    {
        if (!ModelState.IsValid || !await db.Produit.AnyAsync(p => p.Id == produit.Id))
        {
            return BadRequest();
        }
        db.Produit.Update(produit);
        await db.SaveChangesAsync();
        return Ok();
    }

    [HttpPost]
    public async Task<IActionResult> SupprimerProduit(Produit produit)
    {
        var existant = await db.Produit.FindAsync(produit.Id);
        if (existant is null)
        {
            return NotFound();
        }
        db.Produit.Remove(existant);
        await db.SaveChangesAsync();
        return Ok();
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<JsonResult> AjouterEmploye(EmployeView employe)
    {
        if (!ModelState.IsValid)
        {
            return Json(new { success = false, message = "Il y a une ou des erreur(s) dans le formulaire." });
        }

        var utilisateur = new Utilisateur
        {
            Nom = employe.Nom,
            Prenom = employe.Prenom,
            UserName = employe.Identifiant,
            Fonction = "Employe",
        };

        try
        {
            var result = await userManager.CreateAsync(utilisateur, employe.MotDePasseTemporaire);
            if (!result.Succeeded)
            {
                // Code attendu par la vue GestionEmployes pour afficher l'erreur de mot de passe.
                return Json(new { success = false, message = "MDPERROR" });
            }
            await userManager.AddToRoleAsync(utilisateur, "Employe");
        }
        catch (Exception ex)
        {
            // Le détail technique reste dans les logs, jamais dans la réponse au navigateur.
            logger.LogError(ex, "Échec de la création de l'employé {Identifiant}", employe.Identifiant);
            return Json(new { success = false, message = "Une erreur est survenue lors de la création de l'employé." });
        }

        return Json(new { success = true });
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SupprimerEmploye(EmployeView emp)
    {
        var user = await userManager.FindByNameAsync(emp.Identifiant ?? "");
        // Seuls les comptes employés peuvent être supprimés ici (jamais un administrateur ou un client).
        if (user is null || !await userManager.IsInRoleAsync(user, "Employe"))
        {
            return NotFound();
        }
        await userManager.DeleteAsync(user);
        return Ok();
    }
}
