using eGradjaninFBiH.Data;
using eGradjaninFBiH.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eGradjaninFBiH.Controllers;

[Authorize(Roles = "Citizen")]
public class ServicesController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var services = await db.AdministrativeServices.Where(x => x.IsActive).ToListAsync();
        ViewBag.Counts = InstitutionCatalog.All.ToDictionary(i => i.Slug, i => services.Count(s => InstitutionCatalog.GetSlug(s) == i.Slug));
        return View(InstitutionCatalog.All);
    }

    public async Task<IActionResult> Institution(string id)
    {
        var institution = InstitutionCatalog.Find(id);
        if (institution is null) return NotFound();
        var services = await db.AdministrativeServices.Where(x => x.IsActive).ToListAsync();
        var items = services.Where(s => InstitutionCatalog.GetSlug(s) == id).OrderBy(s => s.Name).ToList();
        ViewBag.Institution = institution;
        return View(items);
    }
}
