using System.ComponentModel.DataAnnotations;

namespace ProiectLicenta.Domain.Enums;

/// <summary>
/// Recurența unui eveniment de calendar la CREARE — nu e un câmp persistat pe fiecare
/// instanță (fiecare instanță generată e un rând normal, independent); folosit doar ca
/// să știm cum să generăm seria de instanțe (vezi EvenimentCalendar.GrupRecurentaId).
/// </summary>
public enum TipRecurenta
{
    [Display(Name = "Nu se repetă")]
    NuSeRepeta = 0,

    [Display(Name = "Săptămânal")]
    Saptamanal = 1,

    [Display(Name = "Lunar")]
    Lunar = 2
}
