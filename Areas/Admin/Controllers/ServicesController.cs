using KortyRezerwacje.Data;
using KortyRezerwacje.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KortyRezerwacje.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = SeedData.AdminRole)]
public class ServicesController(ApplicationDbContext db) : Controller
{
    // GET /Admin/Services - lista kortów
    public async Task<IActionResult> Index()
    {
        var services = await db.Services
            .Include(s => s.TimeSlots)
            .OrderBy(s => s.Name)
            .ToListAsync();
        return View(services);
    }

    // GET /Admin/Services/Create
    public IActionResult Create() => View(new Service());

    // POST /Admin/Services/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Description,Price")] Service service)
    {
        if (await db.Services.AnyAsync(s => s.Name == service.Name))
            ModelState.AddModelError(nameof(Service.Name), "Kort o takiej nazwie już istnieje.");

        if (!ModelState.IsValid)
            return View(service);

        db.Services.Add(service);
        await db.SaveChangesAsync();
        TempData["Success"] = $"Dodano kort „{service.Name}”.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Admin/Services/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var service = await db.Services.FindAsync(id);
        return service == null ? NotFound() : View(service);
    }

    // POST /Admin/Services/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,Price")] Service service)
    {
        if (id != service.Id)
            return BadRequest();

        if (await db.Services.AnyAsync(s => s.Name == service.Name && s.Id != id))
            ModelState.AddModelError(nameof(Service.Name), "Kort o takiej nazwie już istnieje.");

        if (!ModelState.IsValid)
            return View(service);

        db.Services.Update(service);
        await db.SaveChangesAsync();
        TempData["Success"] = $"Zapisano zmiany kortu „{service.Name}”.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Admin/Services/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var service = await db.Services.FindAsync(id);
        if (service == null)
            return NotFound();

        // Nie usuwamy kortu, na który ktoś kiedykolwiek rezerwował - chronimy historię
        bool hasReservations = await db.Reservations.AnyAsync(r => r.TimeSlot!.ServiceId == id);
        if (hasReservations)
        {
            TempData["Error"] = $"Nie można usunąć kortu „{service.Name}” – ma rezerwacje.";
            return RedirectToAction(nameof(Index));
        }

        db.Services.Remove(service);   // terminy kortu usuną się kaskadowo
        await db.SaveChangesAsync();
        TempData["Success"] = $"Usunięto kort „{service.Name}”.";
        return RedirectToAction(nameof(Index));
    }
}