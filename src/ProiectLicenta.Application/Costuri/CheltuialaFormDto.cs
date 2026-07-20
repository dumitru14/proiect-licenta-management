using System.ComponentModel.DataAnnotations;
using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Costuri;

public class CheltuialaFormDto
{
    [Required(ErrorMessage = "Descrierea e obligatorie.")]
    [StringLength(300)]
    public string Descriere { get; set; } = string.Empty;

    [Range(0.01, double.MaxValue, ErrorMessage = "Suma trebuie să fie pozitivă.")]
    public decimal Suma { get; set; }

    [Required]
    public DateTime DataCheltuiala { get; set; } = DateTime.Today;

    public CategorieCheltuiala Categorie { get; set; } = CategorieCheltuiala.Altele;

    public Guid? TaskItemId { get; set; }
}
