using System.ComponentModel.DataAnnotations;

namespace ProiectLicenta.Domain.Enums;

public enum TipAlerta
{
    [Display(Name = "Termen apropiat")]
    TermenApropiat = 0,

    [Display(Name = "Întârziat")]
    TaskIntarziat = 1,

    [Display(Name = "Mențiune")]
    Mentiune = 2,

    [Display(Name = "Sistem")]
    Sistem = 3,

    [Display(Name = "Buget depășit")]
    BugetDepasit = 4
}
