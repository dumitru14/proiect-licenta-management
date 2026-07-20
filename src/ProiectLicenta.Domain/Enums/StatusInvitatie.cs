using System.ComponentModel.DataAnnotations;

namespace ProiectLicenta.Domain.Enums;

public enum StatusInvitatie
{
    [Display(Name = "În așteptare")]
    Pending = 0,

    [Display(Name = "Acceptată")]
    Acceptata = 1,

    [Display(Name = "Expirată")]
    Expirata = 2,

    [Display(Name = "Revocată")]
    Revocata = 3
}
