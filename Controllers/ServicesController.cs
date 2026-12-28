using KortyRezerwacje.Data;
using KortyRezerwacje.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KortyRezerwacje.Controllers;

// Publiczna część: lista kortów i wolne terminy - dostępna bez logowania
public class ServicesController(ApplicationDbContext db) : Controller
{
    private const int DaysAhead = 14;   // ile dni do przodu pokazujemy

    // GET /Services
    public async Task<IActionResult> Index()
    {
        var services = await db.Services
            .OrderBy(s => s.Name)
            .ToListAsync();

        return View(services);
    }

    // GET /Services/Details/5 - strona kortu z wyborem dnia
    public async Task<IActionResult> Details(int id)
    {
        var service = await db.Services.FindAsync(id);
        if (service == null)
            return NotFound();

        // Ile wolnych terminów jest w każdym z najbliższych dni (do przycisków dni)
        var starts = await FreeSlotsQuery(id, DateTime.Today, DateTime.Today.AddDays(DaysAhead))
            .Select(t => t.Start)
            .ToListAsync();

        ViewBag.DayCounts = Enumerable.Range(0, DaysAhead)
            .Select(i => DateTime.Today.AddDays(i))
            .ToDictionary(d => d, d => starts.Count(s => s.Date == d));

        return View(service);
    }

    // GET /Services/FreeSlots/5?date=2026-12-30 - zwraca JSON, wywoływane przez AJAX (fetch)
    [HttpGet]
    public async Task<IActionResult> FreeSlots(int id, DateTime date)
    {
        var day = date.Date;
        var slots = await FreeSlotsQuery(id, day, day.AddDays(1))
            .OrderBy(t => t.Start)
            .ToListAsync();

        return Json(slots.Select(t => new
        {
            id = t.Id,
            start = t.Start.ToString("HH:mm"),
            end = t.End.ToString("HH:mm")
        }));
    }

    // Wspólne zapytanie: wolne terminy kortu w przedziale [from, to), tylko przyszłe
    private IQueryable<TimeSlot> FreeSlotsQuery(int serviceId, DateTime from, DateTime to)
    {
        var now = DateTime.Now;
        return db.TimeSlots.Where(t => t.ServiceId == serviceId
            && t.Start >= from && t.Start < to && t.Start > now
            && !t.Reservations.Any(r => r.Status == ReservationStatus.Pending
                                     || r.Status == ReservationStatus.Approved));
    }
}