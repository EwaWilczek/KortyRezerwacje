using System.ComponentModel.DataAnnotations;

namespace KortyRezerwacje.Models
{
    // Termin = konkretna godzina na konkretnym korcie, dodawana przez admina
    public class TimeSlot
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Początek")]
        public DateTime Start { get; set; }

        [Required]
        [Display(Name = "Koniec")]
        public DateTime End { get; set; }

        // Klucz obcy: do którego kortu należy termin
        [Display(Name = "Kort")]
        public int ServiceId { get; set; }
        public Service? Service { get; set; }

        // Relacja: na jeden termin może przypadać wiele rezerwacji (np. odrzucona, potem nowa)
        public List<Reservation> Reservations { get; set; } = new();
    }
}