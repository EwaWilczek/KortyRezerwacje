using System.ComponentModel.DataAnnotations;

namespace KortyRezerwacje.Models
{
    // Usługa = kort tenisowy, który można zarezerwować
    public class Service
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Podaj nazwę kortu")]
        [StringLength(100)]
        [Display(Name = "Nazwa")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        [Display(Name = "Opis")]
        public string? Description { get; set; }

        [Required]
        [Range(1, 1000, ErrorMessage = "Cena musi być od 1 do 1000 zł")]
        [Display(Name = "Cena za godzinę (zł)")]
        public decimal Price { get; set; }

        // Relacja: jeden kort ma wiele terminów
        public List<TimeSlot> TimeSlots { get; set; } = new();
    }
}