using ProiectLicenta.Domain.Common;
using ProiectLicenta.Domain.Enums;

namespace ProiectLicenta.Domain.Entities;

/// <summary>Cheltuială reală înregistrată pe un proiect (folosită în dashboard: buget planificat vs. cheltuit).</summary>
public class CheltuialaProiect : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public Guid ProiectId { get; set; }
    public Proiect Proiect { get; set; } = null!;

    /// <summary>Legătură opțională la un task specific care a generat cheltuiala.</summary>
    public Guid? TaskItemId { get; set; }
    public TaskItem? TaskItem { get; set; }

    public string Descriere { get; set; } = string.Empty;

    public decimal Suma { get; set; }

    public DateTime DataCheltuiala { get; set; }

    public CategorieCheltuiala Categorie { get; set; } = CategorieCheltuiala.Altele;
}
