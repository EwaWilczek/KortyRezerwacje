using KortyRezerwacje.Data;
using KortyRezerwacje.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KortyRezerwacje.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = SeedData.AdminRole)]   // tylko admin!
public class DashboardController(ApplicationDbContext db) : Controller
{
    // GET /Admin  lub  /Admin/Dashboard
    public async Task<IActionResult> Index()
    {
        var now = DateTime.Now;
        var today = DateTime.Today;

        // Pobieramy rezerwacje razem z terminem i kortem (projekt jest mały, więc liczymy w pamięci)
        var reservations = await db.Reservations
            .Include(r => r.TimeSlot!).ThenInclude(t => t.Service)
            .Include(r => r.User)
            .ToListAsync();

        static bool IsActive(Reservation r) =>
            r.Status is ReservationStatus.Pending or ReservationStatus.Approved;

        // Cena rezerwacji = cena za godzinę * długość terminu w godzinach
        static decimal PriceOf(Reservation r) =>
            r.TimeSlot!.Service!.Price * (decimal)(r.TimeSlot.End - r.TimeSlot.Start).TotalHours;

        var model = new DashboardViewModel
        {
            CourtsCount = await db.Services.CountAsync(),
            UsersCount = await db.Users.CountAsync(),
            PendingCount = reservations.Count(r => r.Status == ReservationStatus.Pending && r.TimeSlot!.Start > now),
            ActiveCount = reservations.Count(r => IsActive(r) && r.TimeSlot!.Start > now),
            TodayCount = reservations.Count(r => IsActive(r) && r.TimeSlot!.Start.Date == today),
            FreeSlotsCount = await db.TimeSlots.CountAsync(t => t.Start > now
                && !t.Reservations.Any(r => r.Status == ReservationStatus.Pending
                                         || r.Status == ReservationStatus.Approved)),
            ApprovedRevenue = reservations
                .Where(r => r.Status == ReservationStatus.Approved)
                .Sum(PriceOf),
            CourtStats = reservations
                .Where(IsActive)
                .GroupBy(r => r.TimeSlot!.Service!.Name)
                .Select(g => new CourtStat
                {
                    Name = g.Key,
                    Reservations = g.Count(),
                    Revenue = g.Where(r => r.Status == ReservationStatus.Approved).Sum(PriceOf)
                })
                .OrderByDescending(c => c.Reservations)
                .ToList(),
            LatestPending = reservations
                .Where(r => r.Status == ReservationStatus.Pending && r.TimeSlot!.Start > now)
                .OrderBy(r => r.TimeSlot!.Start)
                .Take(5)
                .ToList()
        };

        return View(model);
    }
}