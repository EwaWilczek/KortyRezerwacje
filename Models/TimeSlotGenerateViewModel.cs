using System.ComponentModel.DataAnnotations;

namespace KortyRezerwacje.Models;

// Formularz generatora terminów w panelu admina (nie jest tabelą w bazie)
public class TimeSlotGenerateViewModel : IValidatableObject
{
    [Display(Name = "Kort")]
    public int ServiceId { get; set; }   // 0 = wszystkie korty

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Od dnia")]
    public DateTime DateFrom { get; set; } = DateTime.Today.AddDays(1);

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Do dnia")]
    public DateTime DateTo { get; set; } = DateTime.Today.AddDays(7);

    [Range(6, 22, ErrorMessage = "Godzina otwarcia: 6–22")]
    [Display(Name = "Od godziny")]
    public int HourFrom { get; set; } = 8;

    [Range(7, 23, ErrorMessage = "Godzina zamknięcia: 7–23")]
    [Display(Name = "Do godziny")]
    public int HourTo { get; set; } = 20;

    [Range(30, 180, ErrorMessage = "Długość: 30–180 minut")]
    [Display(Name = "Długość terminu")]
    public int DurationMinutes { get; set; } = 60;

    // Walidacja zależności między polami (sprawdzana na serwerze)
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (DateFrom.Date < DateTime.Today)
            yield return new ValidationResult("Nie można dodawać terminów w przeszłości.", new[] { nameof(DateFrom) });

        if (DateTo < DateFrom)
            yield return new ValidationResult("Data końcowa nie może być wcześniejsza niż początkowa.", new[] { nameof(DateTo) });

        if ((DateTo - DateFrom).TotalDays > 31)
            yield return new ValidationResult("Możesz wygenerować maksymalnie 31 dni naraz.", new[] { nameof(DateTo) });

        if (HourTo <= HourFrom)
            yield return new ValidationResult("Godzina zamknięcia musi być późniejsza niż otwarcia.", new[] { nameof(HourTo) });
    }
}