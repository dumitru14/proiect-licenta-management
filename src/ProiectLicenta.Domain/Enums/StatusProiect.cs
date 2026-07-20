using System.ComponentModel.DataAnnotations;

namespace ProiectLicenta.Domain.Enums;

public enum StatusProiect
{
    [Display(Name = "Planificat")]
    Planificat = 0,

    [Display(Name = "În desfășurare")]
    InDesfasurare = 1,

    [Display(Name = "În pauză")]
    InPauza = 2,

    [Display(Name = "Finalizat")]
    Finalizat = 3,

    [Display(Name = "Anulat")]
    Anulat = 4
}
