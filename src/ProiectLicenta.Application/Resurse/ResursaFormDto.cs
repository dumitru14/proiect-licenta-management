using System.ComponentModel.DataAnnotations;
using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Resurse;

public class ResursaFormDto
{
    [Required(ErrorMessage = "Numele resursei e obligatoriu.")]
    [StringLength(200)]
    public string Nume { get; set; } = string.Empty;

    public TipResursa Tip { get; set; } = TipResursa.Umana;

    [Range(0, double.MaxValue, ErrorMessage = "Costul nu poate fi negativ.")]
    public decimal CostPerUnitate { get; set; }

    [Required(ErrorMessage = "Unitatea de măsură e obligatorie.")]
    [StringLength(30)]
    public string UnitateMasura { get; set; } = "ora";

    public Guid? UtilizatorId { get; set; }

    public bool EsteActiva { get; set; } = true;
}
