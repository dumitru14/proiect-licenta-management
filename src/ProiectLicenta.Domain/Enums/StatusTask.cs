using System.ComponentModel.DataAnnotations;

namespace ProiectLicenta.Domain.Enums;

public enum StatusTask
{
    [Display(Name = "De făcut")]
    DeFacut = 0,

    [Display(Name = "În lucru")]
    InLucru = 1,

    [Display(Name = "În revizuire")]
    InRevizuire = 2,

    [Display(Name = "Finalizat")]
    Finalizat = 3,

    [Display(Name = "Blocat")]
    Blocat = 4
}
