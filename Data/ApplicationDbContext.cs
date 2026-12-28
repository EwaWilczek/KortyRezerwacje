using KortyRezerwacje.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KortyRezerwacje.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
{
    // Tabele w bazie
    public DbSet<Service> Services => Set<Service>();
    public DbSet<TimeSlot> TimeSlots => Set<TimeSlot>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Najpierw konfiguracja tabel Identity (użytkownicy, role) - musi zostać
        base.OnModelCreating(builder);

        // Cena: 10 cyfr, 2 po przecinku
        builder.Entity<Service>()
            .Property(s => s.Price)
            .HasPrecision(10, 2);

        // Relacja Kort 1 -> wiele Terminów (usunięcie kortu usuwa jego terminy)
        builder.Entity<TimeSlot>()
            .HasOne(t => t.Service)
            .WithMany(s => s.TimeSlots)
            .HasForeignKey(t => t.ServiceId)
            .OnDelete(DeleteBehavior.Cascade);

        // Relacja Termin 1 -> wiele Rezerwacji (nie można usunąć terminu, który ma rezerwacje)
        builder.Entity<Reservation>()
            .HasOne(r => r.TimeSlot)
            .WithMany(t => t.Reservations)
            .HasForeignKey(r => r.TimeSlotId)
            .OnDelete(DeleteBehavior.Restrict);

        // Relacja Użytkownik 1 -> wiele Rezerwacji
        builder.Entity<Reservation>()
            .HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // SEED - korty dodawane do bazy przy migracji
        builder.Entity<Service>().HasData(
            new Service { Id = 1, Name = "Kort ziemny nr 1", Description = "Nawierzchnia ceglana, kort odkryty, oświetlenie wieczorne.", Price = 60 },
            new Service { Id = 2, Name = "Kort ziemny nr 2", Description = "Nawierzchnia ceglana, kort odkryty.", Price = 55 },
            new Service { Id = 3, Name = "Kort twardy", Description = "Nawierzchnia akrylowa, szybka gra, kort odkryty.", Price = 50 },
            new Service { Id = 4, Name = "Kort kryty (hala)", Description = "Kort w hali, gra przez cały rok niezależnie od pogody.", Price = 90 }
        );
    }
}
