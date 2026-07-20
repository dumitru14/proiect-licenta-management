using System.ComponentModel.DataAnnotations;

namespace ProiectLicenta.Domain.Enums;

/// <summary>Prioritate comună — folosită atât de Proiect, cât și de TaskItem.</summary>
public enum Prioritate
{
    [Display(Name = "Scăzută")]
    Scazuta = 0,

    [Display(Name = "Medie")]
    Medie = 1,

    [Display(Name = "Ridicată")]
    Ridicata = 2,

    [Display(Name = "Critică")]
    Critica = 3
}
