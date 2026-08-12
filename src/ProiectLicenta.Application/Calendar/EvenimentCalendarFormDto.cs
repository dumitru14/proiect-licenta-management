using System.ComponentModel.DataAnnotations;
using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Calendar;

public class EvenimentCalendarFormDto
{
    [Required(ErrorMessage = "Titlul e obligatoriu.")]
    [StringLength(300)]
    public string Titlu { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Descriere { get; set; }

    [Required]
    public DateTime DataInceput { get; set; } = DateTime.Today;

    [Required]
    public DateTime DataSfarsit { get; set; } = DateTime.Today;

    public bool EsteToataZiua { get; set; } = true;

    public TipEvenimentCalendar TipEveniment { get; set; } = TipEvenimentCalendar.Sedinta;

    /// <summary>Null = eveniment la nivel de tenant, vizibil tuturor, indiferent de proiect.</summary>
    public Guid? ProiectId { get; set; }

    /// <summary>Doar la creare — generează efectiv toate instanțele din serie, vezi IEvenimentCalendarService.CreateAsync.</summary>
    public TipRecurenta Recurenta { get; set; } = TipRecurenta.NuSeRepeta;

    /// <summary>Obligatoriu dacă Recurenta != NuSeRepeta — nu există recurență infinită.</summary>
    public DateTime? DataSfarsitRecurenta { get; set; }
}
