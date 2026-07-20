using System.ComponentModel.DataAnnotations;

namespace ProiectLicenta.Domain.Enums;

public enum TipResursa
{
    [Display(Name = "Umană")]
    Umana = 0,

    [Display(Name = "Echipament")]
    Echipament = 1,

    [Display(Name = "Material")]
    Material = 2
}
