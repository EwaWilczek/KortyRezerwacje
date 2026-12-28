using KortyRezerwacje.Data;
using KortyRezerwacje.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace KortyRezerwacje.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = SeedData.AdminRole)]
public class TimeSlotsController(ApplicationDbContext db) : Controller
{
    // GET /Admin/TimeSlots?date=2026-12-30&serviceId=1 - terminy jednego dnia
    public async Task<IActionResult> Index(DateTime? date, int? serviceId)
    {
        var day = (date ?? DateTime.Today).Date;

        var query = db.TimeSlots
            .Include(t => t.Service)
            .Include(t => t.Reservations)
            .Where(t => t.Start >= day && t.Start < day.AddDays(1));

        if (serviceId is > 0)
            query = query.Where(t => t.ServiceId == serviceId);

        var slots = await query.OrderBy(t => t.Service!.Name).ThenBy(t => t.Start).ToListAsync();

        ViewBag.Day = day;
        ViewBag.ServiceId = serviceId ?? 0;
        ViewBag.Services = await CourtsSelectListAsync("Wszystkie korty", serviceId ?? 0);
        return View(slots);
    }

    // GET /Admin/TimeSlots/Create - formularz generatora
    public async Task<IActionResult> Create()
    {
        ViewBag.Services = await CourtsSelectListAsync("Wszystkie korty", 0);
        return View(new TimeSlotGenerateViewModel());
    }

    // POST /Admin/TimeSlots/Create - generowanie terminów
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TimeSlotGenerateViewModel form)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Services = await CourtsSelectListAsync("Wszystkie korty", form.ServiceId);
            return View(form);
        }

        var courtIds = form.ServiceId > 0
            ? new List<int> { form.ServiceId }
            : await db.Services.Select(s => s.Id).ToListAsync();

        var rangeStart = form.DateFrom.Date;
        var rangeEnd = form.DateTo.Date.AddDays(1);

        // Istniejące terminy w tym zakresie - żeby nie tworzyć nakładających się
        var existing = await db.TimeSlots
            .Where(t => courtIds.Contains(t.ServiceId) && t.Start < rangeEnd && t.End > rangeStart)
            .ToListAsync();

        int created = 0, skipped = 0;
        for (var day = rangeStart; day < rangeEnd; day = day.AddDays(1))
        {
            foreach (var courtId in courtIds)
            {
                var start = day.AddHours(form.HourFrom);
                var close = day.AddHours(form.HourTo);

                while (start.AddMinutes(form.DurationMinutes) <= close)
                {
                    var end = start.AddMinutes(form.DurationMinutes);
                    bool overlaps = existing.Any(t => t.ServiceId == courtId && t.Start < end && t.End > start);

                    if (overlaps || start <= DateTime.Now)
                    {
                        skipped++;
                    }
                    else
                    {
                        db.TimeSlots.Add(new TimeSlot { ServiceId = courtId, Start = start, End = end });
                        created++;
                    }
                    start = end;
                }
            }
        }

        await db.SaveChangesAsync();
        TempData["Success"] = $"Utworzono {created} terminów." + (skipped > 0 ? $" Pominięto {skipped} (już istniały lub minęły)." : "");
        return RedirectToAction(nameof(Index), new { date = rangeStart.ToString("yyyy-MM-dd"), serviceId = form.ServiceId });
    }

    // POST /Admin/TimeSlots/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var slot = await db.TimeSlots.Include(t => t.Reservations).FirstOrDefaultAsync(t => t.Id == id);
        if (slot == null)
            return NotFound();

        if (slot.Reservations.Any())
        {
            TempData["Error"] = "Nie można usunąć terminu, który ma rezerwacje.";
        }
        else
        {
            db.TimeSlots.Remove(slot);
            await db.SaveChangesAsync();
            TempData["Success"] = "Termin usunięty.";
        }
        return RedirectToAction(nameof(Index), new { date = slot.Start.ToString("yyyy-MM-dd") });
    }

    // Lista kortów do wyboru w formularzu (z opcją "Wszystkie korty")
    private async Task<SelectList> CourtsSelectListAsync(string allLabel, int selected)
    {
        var items = await db.Services.OrderBy(s => s.Name)
            .Select(s => new { s.Id, s.Name }).ToListAsync();
        items.Insert(0, new { Id = 0, Name = allLabel });
        return new SelectList(items, "Id", "Name", selected);
    }
}