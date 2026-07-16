using ProiectLicenta.Domain.Common;
using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Domain.Entities;

public class EvenimentCalendar : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    /// <summary>Null = eveniment la nivel de tenant, nu legat de un proiect anume.</summary>
    public Guid? ProiectId { get; set; }
    public Proiect? Proiect { get; set; }

    public string Titlu { get; set; } = string.Empty;

    public string? Descriere { get; set; }

    public DateTime DataInceput { get; set; }

    public DateTime DataSfarsit { get; set; }

    public bool EsteToataZiua { get; set; }

    public TipEvenimentCalendar TipEveniment { get; set; } = TipEvenimentCalendar.Altele;
}
