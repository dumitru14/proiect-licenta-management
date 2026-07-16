using System.ComponentModel.DataAnnotations;
using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Proiecte;

/// <summary>Model de formular, comun creării și editării unui proiect.</summary>
public class ProiectFormDto
{
    [Required(ErrorMessage = "Numele proiectului e obligatoriu.")]
    [StringLength(200)]
    public string Nume { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Descriere { get; set; }

    [Required]
    public DateTime DataInceput { get; set; } = DateTime.Today;

    [Required]
    public DateTime DataFinalizarePlanificata { get; set; } = DateTime.Today.AddMonths(1);

    public StatusProiect Status { get; set; } = StatusProiect.Planificat;

    public Prioritate Prioritate { get; set; } = Prioritate.Medie;

    [Range(0, double.MaxValue, ErrorMessage = "Bugetul nu poate fi negativ.")]
    public decimal BugetPlanificat { get; set; }
}
