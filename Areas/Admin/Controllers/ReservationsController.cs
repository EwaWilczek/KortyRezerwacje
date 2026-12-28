using KortyRezerwacje.Data;
using KortyRezerwacje.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KortyRezerwacje.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = SeedData.AdminRole)]
public class ReservationsController(ApplicationDbContext db) : Controller
{
    // GET /Admin/Reservations?status=Pending - lista wszystkich rezerwacji z filtrem
    public async Task<IActionResult> Index(ReservationStatus? status)
    {
        var query = db.Reservations
            .Include(r => r.TimeSlot!).ThenInclude(t => t.Service)
            .Include(r => r.User)
            .AsQueryable();

        if (status != null)
            query = query.Where(r => r.Status == status);

        ViewBag.Status = status;
        var list = await query.OrderBy(r => r.TimeSlot!.Start).ToListAsync();
        return View(list);
    }

    // POST /Admin/Reservations/Approve/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Approve(int id) => ChangeStatusAsync(id, ReservationStatus.Approved);

    // POST /Admin/Reservations/Reject/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Reject(int id) => ChangeStatusAsync(id, ReservationStatus.Rejected);

    // Wspólna logika zmiany statusu
    private async Task<IActionResult> ChangeStatusAsync(int id, ReservationStatus newStatus)
    {
        var reservation = await db.Reservations.FindAsync(id);
        if (reservation == null)
            return NotFound();

        if (reservation.Status != ReservationStatus.Pending)
        {
            TempData["Error"] = "Decyzję można podjąć tylko dla rezerwacji oczekującej.";
        }
        else
        {
            reservation.Status = newStatus;
            await db.SaveChangesAsync();
            TempData["Success"] = newStatus == ReservationStatus.Approved
                ? $"Rezerwacja #{id} została zatwierdzona."
                : $"Rezerwacja #{id} została odrzucona - termin znów jest wolny.";
        }

        // Wróć tam, skąd admin kliknął (dashboard albo lista)
        var back = Request.Headers.Referer.ToString();
        return string.IsNullOrEmpty(back) ? RedirectToAction(nameof(Index)) : Redirect(back);
    }
}