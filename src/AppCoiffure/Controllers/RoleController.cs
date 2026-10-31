using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AppCoiffure.Controllers;

/// <summary>Gestion des rôles : réservée à l'administrateur.</summary>
[Authorize(Roles = "Admin")]
public class RoleController(RoleManager<IdentityRole> roleManager) : Controller
{
    [HttpPost]
    public async Task<IActionResult> Create([Required] string name)
    {
        if (ModelState.IsValid)
        {
            var result = await roleManager.CreateAsync(new IdentityRole(name));
            TempData["RoleErreur"] = result.Succeeded ? null : string.Join(" ", result.Errors.Select(e => e.Description));
        }
        return RedirectToAction("GestionRoles", "Admin");
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string id)
    {
        var role = await roleManager.FindByIdAsync(id ?? "");
        // Les rôles dont dépend l'application ne peuvent pas être supprimés.
        if (role is null || DataInitializer.Roles.Contains(role.Name))
        {
            TempData["RoleErreur"] = "Ce rôle ne peut pas être supprimé.";
        }
        else
        {
            await roleManager.DeleteAsync(role);
        }
        return RedirectToAction("GestionRoles", "Admin");
    }
}
