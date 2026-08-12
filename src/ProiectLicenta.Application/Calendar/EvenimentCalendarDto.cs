using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Application.Calendar;

public class EvenimentCalendarDto
{
    public Guid Id { get; set; }
    public Guid? ProiectId { get; set; }
    public string? ProiectNume { get; set; }
    public string Titlu { get; set; } = string.Empty;
    public string? Descriere { get; set; }
    public DateTime DataInceput { get; set; }
    public DateTime DataSfarsit { get; set; }
    public bool EsteToataZiua { get; set; }
    public TipEvenimentCalendar TipEveniment { get; set; }
    public Guid? GrupRecurentaId { get; set; }

    public bool EsteRecurent => GrupRecurentaId is not null;
}
