using System.Diagnostics;
using AppCoiffure.Data;
using AppCoiffure.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AppCoiffure.Controllers;

public class HomeController(SignInManager<Utilisateur> signInManager, ApplicationDbContext db) : Controller
{
    private static readonly string[] TypesProduit = ["shampoing", "extension", "cheveux"];

    public IActionResult Index() => View();

    /// <summary>Déconnexion en POST (avec jeton anti-falsification) : un simple lien ne peut plus déconnecter un visiteur.</summary>
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction(nameof(Index));
    }

    [Route("/Boutique")]
    public async Task<IActionResult> Boutique() => View(await db.Produit.ToListAsync());

    /// <summary>Liste des produits d'un type, chargée en AJAX par la Boutique (lecture seule, donc en GET).</summary>
    [HttpGet]
    public async Task<IActionResult> AfficherPrduits(string TypeProduit)
    {
        var model = TypesProduit.Contains(TypeProduit)
            ? await db.Produit.Where(p => p.Type == TypeProduit).ToListAsync()
            : [];
        return View("ProduitsBoutique", model);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Employe")]
    public async Task<IActionResult> AjouterProduit(Produit produit)
    {
        if (ModelState.IsValid)
        {
            db.Produit.Add(produit);
            await db.SaveChangesAsync();
        }
        return Redirect("/Boutique");
    }

    public IActionResult RendezVous() => View();

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
