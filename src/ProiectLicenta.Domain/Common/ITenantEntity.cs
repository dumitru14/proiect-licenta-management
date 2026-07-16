namespace ProiectLicenta.Domain.Common;

/// <summary>
/// Marchează entitățile care aparțin unui tenant.
/// Folosită de Infrastructure pentru a aplica automat global query filter-ul
/// pe TenantId (izolarea multitenant), fără a repeta filtrul manual la fiecare interogare.
/// </summary>
public interface ITenantEntity
{
    Guid TenantId { get; set; }
}
