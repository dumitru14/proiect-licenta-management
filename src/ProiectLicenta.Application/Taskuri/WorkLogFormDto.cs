using System.ComponentModel.DataAnnotations;

namespace ProiectLicenta.Application.Taskuri;

public class WorkLogFormDto
{
    [Required(ErrorMessage = "Data e obligatorie.")]
    public DateTime Data { get; set; } = DateTime.Today;

    [Range(0.25, 24, ErrorMessage = "Orele lucrate trebuie să fie între 0.25 și 24.")]
    public decimal OreLucrate { get; set; } = 1;

    [StringLength(500)]
    public string? Descriere { get; set; }
}
