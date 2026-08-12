using System.ComponentModel.DataAnnotations;

namespace ProiectLicenta.Domain.Enums;

public enum TipActiuneAudit
{
    [Display(Name = "Creare")]
    Creare = 0,

    [Display(Name = "Modificare")]
    Modificare = 1,

    [Display(Name = "Ștergere")]
    Stergere = 2,

    [Display(Name = "Autentificare")]
    Autentificare = 3
}
