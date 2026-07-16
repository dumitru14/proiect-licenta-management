using ProiectLicenta.Domain.Common;

namespace ProiectLicenta.Domain.Entities;

/// <summary>Organizația (tenant) care folosește aplicația. Rădăcina izolării multitenant.</summary>
public class Tenant : BaseEntity
{
    public string Nume { get; set; } = string.Empty;

    /// <summary>Identificator unic, prietenos (ex. pentru URL/subdomeniu).</summary>
    public string Slug { get; set; } = string.Empty;

    public bool EsteActiv { get; set; } = true;

    public ICollection<ApplicationUser> Utilizatori { get; set; } = new List<ApplicationUser>();
    public ICollection<Proiect> Proiecte { get; set; } = new List<Proiect>();
}
