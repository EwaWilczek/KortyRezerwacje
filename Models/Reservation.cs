using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace KortyRezerwacje.Models
{
    // Możliwe statusy rezerwacji
    public enum ReservationStatus
    {
        [Display(Name = "Oczekuje")]    Pending,
        [Display(Name = "Zatwierdzona")] Approved,
        [Display(Name = "Odrzucona")]   Rejected,
        [Display(Name = "Anulowana")]   Cancelled
    }

    // Rezerwacja = użytkownik rezerwuje konkretny termin
    public class Reservation
    {
        public int Id { get; set; }

        // Klucz obcy: który termin
        [Display(Name = "Termin")]
        public int TimeSlotId { get; set; }
        public TimeSlot? TimeSlot { get; set; }

        // Klucz obcy: który użytkownik (Identity używa string jako Id)
        public string UserId { get; set; } = string.Empty;
        public IdentityUser? User { get; set; }

        [Required(ErrorMessage = "Podaj numer telefonu")]
        [Phone(ErrorMessage = "Niepoprawny numer telefonu")]
        [Display(Name = "Telefon")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Range(1, 4, ErrorMessage = "Na korcie mogą grać 1–4 osoby")]
        [Display(Name = "Liczba graczy")]
        public int PlayersCount { get; set; } = 2;

        [StringLength(300)]
        [Display(Name = "Uwagi")]
        public string? Notes { get; set; }

        [Display(Name = "Status")]
        public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

        [Display(Name = "Utworzono")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}