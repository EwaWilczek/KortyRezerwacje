using KortyRezerwacje.Data;
using KortyRezerwacje.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace KortyRezerwacje.Controllers;

// Rezerwacje użytkownika - tylko dla zalogowanych
[Authorize]
public class ReservationsController(ApplicationDbContext db, UserManager<IdentityUser> userManager) : Controller
{
    private string CurrentUserId => userManager.GetUserId(User)!;

    // GET /Reservations - Moje rezerwacje
    public async Task<IActionResult> Index()
    {
        var userId = CurrentUserId;
        var reservations = await db.Reservations
            .Include(r => r.TimeSlot!).ThenInclude(t => t.Service)
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.TimeSlot!.Start)
            .ToListAsync();

        return View(reservations);
    }

    // GET /Reservations/Create?slotId=5 - formularz rezerwacji
    public async Task<IActionResult> Create(int slotId)
    {
        if (!await IsSlotFreeAsync(slotId))
        {
            TempData["Error"] = "Ten termin jest już zajęty lub minął. Wybierz inny.";
            return RedirectToAction("Index", "Services");
        }

        var reservation = new Reservation
        {
            TimeSlotId = slotId,
            TimeSlot = await db.TimeSlots.Include(t => t.Service).FirstAsync(t => t.Id == slotId)
        };
        return View(reservation);
    }

    // POST /Reservations/Create - zapis rezerwacji
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("TimeSlotId,PhoneNumber,PlayersCount,Notes")] Reservation reservation)
    {
        ModelState.Remove(nameof(Reservation.UserId)); // UserId ustawiamy sami, nie z formularza

        if (!await IsSlotFreeAsync(reservation.TimeSlotId))
            ModelState.AddModelError("", "Ten termin jest już zajęty lub minął. Wybierz inny.");

        if (!ModelState.IsValid)
        {
            reservation.TimeSlot = await db.TimeSlots.Include(t => t.Service)
                .FirstOrDefaultAsync(t => t.Id == reservation.TimeSlotId);
            return View(reservation);
        }

        reservation.UserId = CurrentUserId;
        reservation.Status = ReservationStatus.Pending;
        reservation.CreatedAt = DateTime.Now;

        db.Reservations.Add(reservation);
        await db.SaveChangesAsync();

        TempData["Success"] = "Rezerwacja wysłana! Czeka na zatwierdzenie przez administratora.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Reservations/Edit/3 - formularz edycji
    public async Task<IActionResult> Edit(int id)
    {
        var reservation = await FindMyActiveReservationAsync(id);
        if (reservation == null)
            return NotFound();

        await LoadSlotOptionsAsync(reservation);
        return View(reservation);
    }

    // POST /Reservations/Edit/3 - zapis zmian
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("TimeSlotId,PhoneNumber,PlayersCount,Notes")] Reservation form)
    {
        var reservation = await FindMyActiveReservationAsync(id);
        if (reservation == null)
            return NotFound();

        ModelState.Remove(nameof(Reservation.UserId));

        bool slotChanged = form.TimeSlotId != reservation.TimeSlotId;
        if (slotChanged)
        {
            var newSlot = await db.TimeSlots.FindAsync(form.TimeSlotId);
            if (newSlot == null || newSlot.ServiceId != reservation.TimeSlot!.ServiceId
                || !await IsSlotFreeAsync(form.TimeSlotId, id))
            {
                ModelState.AddModelError(nameof(Reservation.TimeSlotId), "Wybrany termin jest niedostępny.");
            }
        }

        if (!ModelState.IsValid)
        {
            form.Id = id;
            form.TimeSlot = reservation.TimeSlot;
            form.Status = reservation.Status;
            await LoadSlotOptionsAsync(form);
            return View(form);
        }

        reservation.PhoneNumber = form.PhoneNumber;
        reservation.PlayersCount = form.PlayersCount;
        reservation.Notes = form.Notes;

        if (slotChanged)
        {
            reservation.TimeSlotId = form.TimeSlotId;
            reservation.Status = ReservationStatus.Pending; // nowy termin = ponowne zatwierdzenie
        }

        await db.SaveChangesAsync();

        TempData["Success"] = slotChanged
            ? "Zmieniono termin - rezerwacja czeka na ponowne zatwierdzenie."
            : "Zapisano zmiany.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Reservations/Cancel/3 - anulowanie (soft delete)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var reservation = await FindMyActiveReservationAsync(id);
        if (reservation == null)
            return NotFound();

        reservation.Status = ReservationStatus.Cancelled;
        await db.SaveChangesAsync();

        TempData["Success"] = "Rezerwacja została anulowana.";
        return RedirectToAction(nameof(Index));
    }

    // ===== Metody pomocnicze =====

    // Czy termin jest wolny: w przyszłości i bez aktywnej rezerwacji (poza ewentualnie edytowaną)
    private Task<bool> IsSlotFreeAsync(int slotId, int? ignoreReservationId = null)
    {
        var now = DateTime.Now;
        return db.TimeSlots.AnyAsync(t => t.Id == slotId && t.Start > now
            && !t.Reservations.Any(r => r.Id != ignoreReservationId
                && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved)));
    }

    // Rezerwacja zalogowanego użytkownika, którą jeszcze można edytować/anulować
    private Task<Reservation?> FindMyActiveReservationAsync(int id)
    {
        var userId = CurrentUserId;
        var now = DateTime.Now;
        return db.Reservations
            .Include(r => r.TimeSlot!).ThenInclude(t => t.Service)
            .FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId
                && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved)
                && r.TimeSlot!.Start > now);
    }

    // Lista terminów do wyboru przy edycji: wolne terminy tego samego kortu + obecny
    private async Task LoadSlotOptionsAsync(Reservation reservation)
    {
        var now = DateTime.Now;
        var serviceId = reservation.TimeSlot!.ServiceId;
        var reservationId = reservation.Id;

        var slots = await db.TimeSlots
            .Where(t => t.ServiceId == serviceId && t.Start > now
                && !t.Reservations.Any(r => r.Id != reservationId
                    && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved)))
            .OrderBy(t => t.Start)
            .ToListAsync();

        ViewBag.Slots = new SelectList(
            slots.Select(t => new { t.Id, Text = t.Start.ToString("dddd dd.MM, HH:mm") + " – " + t.End.ToString("HH:mm") }),
            "Id", "Text", reservation.TimeSlotId);
    }
}