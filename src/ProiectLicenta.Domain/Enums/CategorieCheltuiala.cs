using System.ComponentModel.DataAnnotations;

namespace ProiectLicenta.Domain.Enums;

public enum CategorieCheltuiala
{
    [Display(Name = "Resurse")]
    Resurse = 0,

    [Display(Name = "Servicii")]
    Servicii = 1,

    [Display(Name = "Echipamente")]
    Echipamente = 2,

    [Display(Name = "Altele")]
    Altele = 3
}
