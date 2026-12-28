using KortyRezerwacje.Data;
using KortyRezerwacje.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KortyRezerwacje.Controllers;

// Publiczna część: lista kortów i wolne terminy - dostępna bez logowania
public class ServicesController(ApplicationDbContext db) : Controller
{
    // GET /Services
    public async Task<IActionResult> Index()
    {
        var services = await db.Services
            .OrderBy(s => s.Name)
            .ToListAsync();

        return View(services);
    }

    // GET /Services/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var service = await db.Services.FirstOrDefaultAsync(s => s.Id == id);
        if (service == null)
            return NotFound();

        // Wolne terminy = w przyszłości i bez aktywnej rezerwacji (oczekującej lub zatwierdzonej)
        var now = DateTime.Now;
        ViewBag.FreeSlots = await db.TimeSlots
            .Where(t => t.ServiceId == id && t.Start > now
                && !t.Reservations.Any(r => r.Status == ReservationStatus.Pending
                                         || r.Status == ReservationStatus.Approved))
            .OrderBy(t => t.Start)
            .ToListAsync();

        return View(service);
    }
}