using System.ComponentModel.DataAnnotations;

namespace ProiectLicenta.Domain.Enums;

public enum TipEvenimentCalendar
{
    [Display(Name = "Ședință")]
    Sedinta = 0,

    [Display(Name = "Termen")]
    Termen = 1,

    [Display(Name = "Milestone")]
    Milestone = 2,

    [Display(Name = "Altele")]
    Altele = 3
}
