using System.ComponentModel.DataAnnotations;
using AppCoiffure.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AppCoiffure.Controllers;

/// <summary>Gestion des comptes du personnel : réservée à l'administrateur.</summary>
[Authorize(Roles = "Admin")]
public class EmployeController(UserManager<Utilisateur> userManager) : Controller
{
    [HttpPost]
    public async Task<IActionResult> Create([Required] string nom, [Required] string prenom, [Required] string courriel, [Required] string NumeroEmp)
    {
        if (ModelState.IsValid)
        {
            await userManager.CreateAsync(new Utilisateur
            {
                Email = courriel,
                Nom = nom,
                Prenom = prenom,
                NumeroEmploye = NumeroEmp,
            });
        }
        return RedirectToAction("GestionRoles", "Admin");
    }

    /// <summary>
    /// Change le rôle d'un compte. Auparavant accessible en GET sans connexion :
    /// n'importe qui pouvait se donner le rôle Admin. Désormais POST, Admin uniquement, rôle vérifié.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> ModifierRole(string role, string user)
    {
        if (!DataInitializer.Roles.Contains(role))
        {
            return BadRequest();
        }

        var utilisateur = await userManager.FindByIdAsync(user ?? "");
        if (utilisateur is null)
        {
            return NotFound();
        }

        var rolesActuels = await userManager.GetRolesAsync(utilisateur);
        if (rolesActuels.Count != 0)
        {
            await userManager.RemoveFromRolesAsync(utilisateur, rolesActuels);
        }
        await userManager.AddToRoleAsync(utilisateur, role);
        return RedirectToAction("GestionEmployes", "Admin");
    }
}
